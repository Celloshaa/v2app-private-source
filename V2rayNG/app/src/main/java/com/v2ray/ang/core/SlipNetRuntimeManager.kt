package com.v2ray.ang.core

import android.content.Context
import android.os.Build
import com.v2ray.ang.AppConfig
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.fmt.SlipNetFmt
import com.v2ray.ang.util.LogUtil
import java.io.File
import java.net.InetSocketAddress
import java.net.Socket
import java.util.ArrayDeque

/**
 * Thin owner for the embedded SlipNet CLI.
 *
 * It owns only process lifecycle, local SOCKS readiness and bounded scanner execution.
 * The SlipNet CLI remains the protocol/scanner authority.
 */
object SlipNetRuntimeManager {
    private const val BINARY_NAME = "libslipnet_exec.so"
    private const val START_TIMEOUT_MS = 15_000L
    private const val STOP_TIMEOUT_MS = 2_000L
    private const val LOG_TAIL_LINES = 40
    private const val LOG_LINE_LIMIT = 512

    data class StartResult(val success: Boolean, val message: String = "")
    data class ScanResult(val success: Boolean, val output: String, val message: String = "")

    @Volatile
    private var process: Process? = null
    @Volatile
    private var unexpectedExitCallback: (() -> Unit)? = null
    private val logTail = ArrayDeque<String>()

    @Synchronized
    fun start(
        context: Context,
        profile: ProfileItem,
        onUnexpectedExit: (() -> Unit)? = null,
    ): StartResult {
        if (profile.configType != EConfigType.SLIPNET) {
            return StartResult(false, "Selected profile is not SlipNet.")
        }
        val rawUri = profile.server
        if (!SlipNetFmt.isSupported(rawUri)) {
            return StartResult(false, "SlipNet profile URI is missing or unsupported.")
        }

        stop()
        clearLogTail()

        val binary = binaryFile(context)
        if (!binary.isFile) {
            return StartResult(false, "SlipNet runtime is not packaged for this device ABI.")
        }

        RuntimeJournal.record(context, "slipnet_starting")
        return try {
            val started = ProcessBuilder(buildConnectCommand(binary.absolutePath, rawUri!!))
                .redirectErrorStream(true)
                .directory(context.filesDir)
                .start()
            process = started
            unexpectedExitCallback = onUnexpectedExit
            collectOutput(started, context)

            if (!waitForSocksReady(started, START_TIMEOUT_MS)) {
                val evidence = recentLog().takeIf { it.isNotBlank() }
                stop()
                StartResult(
                    false,
                    evidence?.let { "SlipNet SOCKS endpoint did not become ready. $it" }
                        ?: "SlipNet SOCKS endpoint did not become ready."
                )
            } else {
                RuntimeJournal.record(context, "slipnet_ready")
                StartResult(true)
            }
        } catch (e: Exception) {
            stop()
            LogUtil.e(AppConfig.TAG, "SlipNet failed to start: ${e.javaClass.simpleName}")
            StartResult(false, "SlipNet failed to start (${e.javaClass.simpleName}).")
        }
    }

    @Synchronized
    fun stop() {
        unexpectedExitCallback = null
        val running = process ?: return
        process = null
        runCatching { running.destroy() }

        val deadline = System.currentTimeMillis() + STOP_TIMEOUT_MS
        while (isAlive(running) && System.currentTimeMillis() < deadline) {
            Thread.sleep(50)
        }
        if (isAlive(running) && Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            runCatching { running.destroyForcibly() }
        }
        LogUtil.i(AppConfig.TAG, "SlipNet stage=inactive")
    }

    fun isRunning(): Boolean = process?.let(::isAlive) == true

    /**
     * Runs one bounded resolver verification through the original SlipNet scanner.
     * A single resolver is required so the host never turns this into a broad scanner.
     */
    fun scanResolver(
        context: Context,
        profile: ProfileItem,
        resolverIp: String,
        timeoutMs: Long = 20_000L,
    ): ScanResult {
        val rawUri = profile.server
        if (profile.configType != EConfigType.SLIPNET || !SlipNetFmt.isSupported(rawUri)) {
            return ScanResult(false, "", "SlipNet profile URI is missing or unsupported.")
        }
        if (resolverIp.isBlank()) {
            return ScanResult(false, "", "Resolver IP is required.")
        }

        val binary = binaryFile(context)
        if (!binary.isFile) {
            return ScanResult(false, "", "SlipNet runtime is not packaged for this device ABI.")
        }

        val scanner = try {
            ProcessBuilder(
                binary.absolutePath,
                "scan",
                "--config",
                rawUri!!,
                "--ip",
                resolverIp,
                "--verify",
                "--probes",
                "3",
                "--threshold",
                "2",
                "--concurrency",
                "1",
            )
                .redirectErrorStream(true)
                .directory(context.filesDir)
                .start()
        } catch (e: Exception) {
            return ScanResult(false, "", "SlipNet scanner failed to start (${e.javaClass.simpleName}).")
        }

        val output = StringBuilder()
        val reader = Thread {
            scanner.inputStream.bufferedReader().useLines { lines ->
                lines.forEach { line ->
                    val safe = sanitize(line)
                    synchronized(output) {
                        if (output.length < 65_536) {
                            val remaining = 65_536 - output.length
                            output.append(safe.take(remaining)).append('\n')
                        }
                    }
                }
            }
        }.apply {
            isDaemon = true
            start()
        }

        val deadline = System.currentTimeMillis() + timeoutMs
        while (isAlive(scanner) && System.currentTimeMillis() < deadline) {
            Thread.sleep(50)
        }
        val timedOut = isAlive(scanner)
        if (timedOut) {
            runCatching { scanner.destroy() }
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O && isAlive(scanner)) {
                runCatching { scanner.destroyForcibly() }
            }
        }
        runCatching { reader.join(500) }

        val text = synchronized(output) { output.toString().trim() }
        val code = if (timedOut) -1 else runCatching { scanner.exitValue() }.getOrDefault(-1)
        return when {
            timedOut -> ScanResult(false, text, "SlipNet scanner timed out.")
            code == 0 -> ScanResult(true, text)
            else -> ScanResult(false, text, "SlipNet scanner exited with code $code.")
        }
    }

    internal fun buildConnectCommand(binaryPath: String, rawUri: String): List<String> =
        listOf(
            binaryPath,
            "--host",
            AppConfig.LOOPBACK,
            "--port",
            AppConfig.PORT_SLIPNET,
            rawUri,
        )

    private fun binaryFile(context: Context): File =
        File(context.applicationInfo.nativeLibraryDir, BINARY_NAME)

    fun isBridgeReady(timeoutMs: Long = 700L): Boolean {
        val deadline = System.currentTimeMillis() + timeoutMs.coerceAtLeast(1L)
        do {
            if (probeSocksReady()) return true
            if (System.currentTimeMillis() < deadline) Thread.sleep(100)
        } while (System.currentTimeMillis() < deadline)
        return false
    }

    private fun waitForSocksReady(started: Process, timeoutMs: Long): Boolean {
        LogUtil.i(AppConfig.TAG, "SlipNet stage=waiting_socks")
        val deadline = System.currentTimeMillis() + timeoutMs

        while (System.currentTimeMillis() < deadline) {
            if (!isAlive(started)) return false
            if (probeSocksReady() && isAlive(started)) return true
            Thread.sleep(100)
        }
        return false
    }

    private fun probeSocksReady(): Boolean = runCatching {
        Socket().use { socket ->
            socket.soTimeout = 500
            socket.connect(InetSocketAddress(AppConfig.LOOPBACK, AppConfig.PORT_SLIPNET.toInt()), 500)
            socket.getOutputStream().write(byteArrayOf(0x05, 0x01, 0x00))
            socket.getOutputStream().flush()

            val reply = ByteArray(2)
            val read = socket.getInputStream().read(reply)
            read == 2 && reply[0] == 0x05.toByte() && reply[1] == 0x00.toByte()
        }
    }.getOrDefault(false)

    private fun collectOutput(started: Process, context: Context) {
        Thread {
            started.inputStream.bufferedReader().useLines { lines ->
                lines.forEach { appendLog(sanitize(it)) }
            }

            val callback = synchronized(SlipNetRuntimeManager) {
                if (process !== started) {
                    null
                } else {
                    process = null
                    unexpectedExitCallback.also { unexpectedExitCallback = null }
                }
            }
            if (callback != null) {
                RuntimeJournal.record(context, "slipnet_exit")
                LogUtil.e(AppConfig.TAG, "SlipNet process exited unexpectedly")
                callback.invoke()
            }
        }.apply {
            isDaemon = true
            start()
        }
    }

    private fun appendLog(line: String) {
        if (line.isBlank()) return
        synchronized(logTail) {
            if (logTail.size >= LOG_TAIL_LINES) logTail.removeFirst()
            logTail.addLast(line.take(LOG_LINE_LIMIT))
        }
    }

    private fun clearLogTail() = synchronized(logTail) { logTail.clear() }

    private fun recentLog(): String =
        synchronized(logTail) { logTail.joinToString(" | ") }

    private fun sanitize(value: String): String =
        value
            .replace(Regex("(?i)slipnet(?:-enc)?://\\S+"), "<redacted-slipnet-uri>")
            .replace(Regex("(?i)(password|passwd|token|secret)=\\S+"), "$1=<redacted>")

    private fun isAlive(candidate: Process): Boolean =
        try {
            candidate.exitValue()
            false
        } catch (_: IllegalThreadStateException) {
            true
        }
}
