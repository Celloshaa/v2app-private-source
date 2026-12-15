package com.v2ray.ang.core

import android.content.Context
import android.os.Build
import com.v2ray.ang.AppConfig
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.fmt.SlipNetFmt
import com.v2ray.ang.util.LogUtil
import com.v2ray.ang.util.Utils
import java.io.File
import java.io.IOException
import java.net.InetSocketAddress
import java.net.Socket
import java.util.ArrayDeque
import java.util.UUID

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
    data class ScanOptions(
        val useConfig: Boolean = true,
        val domain: String? = null,
        val resolverFile: String? = null,
        val resolverIp: String? = null,
        val resolverIps: String? = null,
        val timeoutMs: Int? = null,
        val concurrency: Int? = null,
        val dnsPort: Int? = null,
        val e2e: Boolean = false,
        val e2eOnly: Boolean = false,
        val publicKey: String? = null,
        val noizDns: Boolean = false,
        val vayDns: Boolean = false,
        val e2eConcurrency: Int? = null,
        val e2eTimeoutMs: Int? = null,
        val e2eUrl: String? = null,
        val e2eThreshold: Int? = null,
        val verify: Boolean = false,
        val prismTimeoutMs: Int? = null,
        val probes: Int? = null,
        val threshold: Int? = null,
        val responseSize: Int? = null,
        val prefilter: Boolean = false,
        val maxQuerySize: Int? = null,
        val outputPath: String? = null,
    )

    @Volatile
    private var process: Process? = null
    @Volatile
    private var scannerProcess: Process? = null
    @Volatile
    private var scannerCancelled = false
    @Volatile
    private var currentBridgeHost = AppConfig.LOOPBACK
    @Volatile
    private var currentBridgePort = AppConfig.PORT_SLIPNET.toInt()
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
            val bridgeHost = bridgeHost(profile)
            val bridgePort = bridgePort(profile)
            val started = ProcessBuilder(buildConnectCommand(binary.absolutePath, profile))
                .redirectErrorStream(true)
                .directory(context.filesDir)
                .start()
            process = started
            currentBridgeHost = bridgeHost
            currentBridgePort = bridgePort
            unexpectedExitCallback = onUnexpectedExit
            collectOutput(started, context)

            if (!waitForSocksReady(started, START_TIMEOUT_MS, bridgeHost, bridgePort)) {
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
        val running = process
        process = null
        currentBridgeHost = AppConfig.LOOPBACK
        currentBridgePort = AppConfig.PORT_SLIPNET.toInt()
        if (running == null) return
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
     * Full UI projection of the pinned SlipNet scanner. When no resolver override is supplied,
     * no --ip/--ips flag is emitted so the CLI uses its own embedded v2.5.5 resolver list.
     */
    fun scan(
        context: Context,
        profile: ProfileItem,
        options: ScanOptions = ScanOptions(),
        onOutput: ((String) -> Unit)? = null,
    ): ScanResult {
        val rawUri = profile.server
        if (profile.configType != EConfigType.SLIPNET) {
            return ScanResult(false, "", "Selected profile is not SlipNet.")
        }
        if (options.useConfig && !SlipNetFmt.isSupported(rawUri)) {
            return ScanResult(false, "", "SlipNet profile URI is missing or unsupported.")
        }
        if (!options.useConfig && options.domain.isNullOrBlank()) {
            return ScanResult(false, "", "A scan domain is required when the profile config is not used.")
        }

        val binary = binaryFile(context)
        if (!binary.isFile) {
            return ScanResult(false, "", "SlipNet runtime is not packaged for this device ABI.")
        }

        val overrideCount = listOf(options.resolverFile, options.resolverIp, options.resolverIps)
            .count { !it.isNullOrBlank() }
        if (overrideCount > 1) {
            return ScanResult(false, "", "Use only one resolver override: file, single IP, or pasted IP list.")
        }

        var temporaryResolver: File? = null
        var temporaryOutput: File? = null
        val resolverPath = when {
            !options.resolverIp.isNullOrBlank() -> null
            !options.resolverFile.isNullOrBlank() -> {
                val file = File(options.resolverFile.trim())
                if (!file.isFile) return ScanResult(false, "", "The custom resolver file does not exist.")
                file.absolutePath
            }
            !options.resolverIps.isNullOrBlank() -> {
                val ips = options.resolverIps
                    .split(Regex("[\\s,;]+"))
                    .map(String::trim)
                    .filter(String::isNotEmpty)
                    .filter(Utils::isPureIpAddress)
                    .distinct()
                if (ips.isEmpty()) {
                    return ScanResult(false, "", "The pasted resolver list contains no valid IP addresses.")
                }
                File(context.cacheDir, "slipnet-resolvers-${UUID.randomUUID()}.txt").also {
                    it.writeText(ips.joinToString("\n", postfix = "\n"))
                    temporaryResolver = it
                }.absolutePath
            }
            else -> null
        }

        val outputFile = options.outputPath?.trim()?.takeIf { it.isNotEmpty() }?.let(::File)
            ?: File(context.cacheDir, "slipnet-results-${UUID.randomUUID()}.txt").also { temporaryOutput = it }

        val scanner = try {
            ProcessBuilder(buildScanCommand(binary.absolutePath, profile, options, resolverPath, outputFile.absolutePath))
                .redirectErrorStream(true)
                .directory(context.filesDir)
                .start()
        } catch (e: Exception) {
            temporaryResolver?.delete()
            temporaryOutput?.delete()
            return ScanResult(false, "", "SlipNet scanner failed to start (${e.javaClass.simpleName}).")
        }

        synchronized(this) {
            if (scannerProcess?.let(::isAlive) == true) {
                runCatching { scanner.destroy() }
                temporaryResolver?.delete()
                temporaryOutput?.delete()
                return ScanResult(false, "", "SlipNet scanner is already running.")
            }
            scannerCancelled = false
            scannerProcess = scanner
        }

        val output = StringBuilder()
        val reader = Thread {
            try {
                scanner.inputStream.bufferedReader().useLines { lines ->
                    lines.forEach { line ->
                        val safe = sanitize(line)
                        synchronized(output) {
                            if (output.length < 65_536) {
                                val remaining = 65_536 - output.length
                                output.append(safe.take(remaining)).append('\n')
                            }
                        }
                        onOutput?.invoke(safe)
                    }
                }
            } catch (e: IOException) {
                // cancelScan() intentionally destroys the child process, which closes stdout.
                // A closed stream is normal cancellation lifecycle, not an app crash.
                if (!scannerCancelled && isAlive(scanner)) {
                    val safe = "SlipNet scanner output closed unexpectedly (" + e.javaClass.simpleName + ")."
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

        return try {
            val code = scanner.waitFor()
            runCatching { reader.join(500) }
            if (outputFile.isFile) {
                val safeFile = sanitize(outputFile.readText())
                if (safeFile.isNotBlank()) {
                    synchronized(output) {
                        if (output.isNotEmpty()) output.append('\n')
                        output.append(safeFile.take((65_536 - output.length).coerceAtLeast(0)))
                    }
                }
            }
            val text = synchronized(output) { output.toString().trim() }
            when {
                scannerCancelled -> ScanResult(false, text, "SlipNet scan cancelled.")
                code == 0 -> ScanResult(true, text, "SlipNet scan completed.")
                else -> ScanResult(false, text, "SlipNet scanner exited with code $code.")
            }
        } catch (e: Exception) {
            ScanResult(false, synchronized(output) { output.toString().trim() },
                "SlipNet scanner failed (${e.javaClass.simpleName}).")
        } finally {
            synchronized(this) {
                if (scannerProcess === scanner) scannerProcess = null
            }
            temporaryResolver?.delete()
            temporaryOutput?.delete()
            runCatching { scanner.destroy() }
        }
    }

    /**
     * Backward-compatible focused resolver check used by existing contracts/tools.
     */
    fun scanResolver(
        context: Context,
        profile: ProfileItem,
        resolverIp: String,
        timeoutMs: Long = 20_000L,
    ): ScanResult = scan(
        context = context,
        profile = profile,
        options = ScanOptions(
            resolverIp = resolverIp,
            timeoutMs = timeoutMs.coerceAtMost(Int.MAX_VALUE.toLong()).toInt(),
            verify = true,
            probes = 3,
            threshold = 2,
            concurrency = 1,
        ),
    )

    @Synchronized
    fun cancelScan() {
        scannerCancelled = true
        val scanner = scannerProcess ?: return
        scannerProcess = null
        runCatching { scanner.destroy() }
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O && isAlive(scanner)) {
            runCatching { scanner.destroyForcibly() }
        }
    }

    fun isScannerRunning(): Boolean = scannerProcess?.let(::isAlive) == true

    internal fun bridgeHost(profile: ProfileItem): String {
        val listen = profile.slipNetHost?.trim().orEmpty().ifBlank { AppConfig.LOOPBACK }
        return if (listen == "0.0.0.0" || listen == "::") AppConfig.LOOPBACK else listen
    }

    internal fun bridgePort(profile: ProfileItem): Int =
        profile.slipNetPort?.takeIf { it in 1..65535 } ?: AppConfig.PORT_SLIPNET.toInt()

    private fun listenHost(profile: ProfileItem): String =
        profile.slipNetHost?.trim().orEmpty().ifBlank { AppConfig.LOOPBACK }

    internal fun buildConnectCommand(binaryPath: String, rawUri: String): List<String> =
        buildConnectCommand(binaryPath, ProfileItem.create(EConfigType.SLIPNET).apply { server = rawUri })

    internal fun buildConnectCommand(binaryPath: String, profile: ProfileItem): List<String> = buildList {
        add(binaryPath)
        add("--host")
        add(listenHost(profile))
        add("--port")
        add(bridgePort(profile).toString())
        addOption(this, "--dns", profile.slipNetDns)
        if (profile.slipNetDirect == true) add("--direct")
        addOption(this, "--utls", profile.slipNetUtls)
        addOption(this, "--max-query-size", profile.slipNetMaxQuerySize)
        addOption(this, "--max-qname-len", profile.slipNetMaxQnameLen)
        addOption(this, "--resolver-mode", profile.slipNetResolverMode)
        addOption(this, "--spread-count", profile.slipNetSpreadCount)
        addOption(this, "--vaydns-record-type", profile.slipNetVayRecordType)
        addOption(this, "--vaydns-rps", profile.slipNetVayRps, allowZero = true)
        if (profile.slipNetVayDnsttCompat == true) add("--vaydns-dnstt-compat")
        addOption(this, "--vaydns-idle-timeout", profile.slipNetVayIdleTimeout)
        addOption(this, "--vaydns-keepalive", profile.slipNetVayKeepalive)
        addOption(this, "--vaydns-udp-timeout", profile.slipNetVayUdpTimeout)
        addOption(this, "--vaydns-max-labels", profile.slipNetVayMaxLabels, allowZero = true)
        addOption(this, "--vaydns-client-id-size", profile.slipNetVayClientIdSize)
        add(requireNotNull(profile.server))
    }

    internal fun buildScanCommand(
        binaryPath: String,
        profile: ProfileItem,
        options: ScanOptions,
        resolverPath: String?,
        outputPath: String,
    ): List<String> = buildList {
        add(binaryPath)
        add("scan")
        if (options.useConfig) {
            add("--config")
            add(requireNotNull(profile.server))
        } else {
            add("--domain")
            add(requireNotNull(options.domain).trim())
        }
        if (!options.resolverIp.isNullOrBlank()) {
            add("--ip")
            add(options.resolverIp.trim())
        } else if (!resolverPath.isNullOrBlank()) {
            add("--ips")
            add(resolverPath)
        }
        addOption(this, "--timeout", options.timeoutMs)
        addOption(this, "--concurrency", options.concurrency)
        addOption(this, "--port", options.dnsPort)
        if (options.e2e) add("--e2e")
        if (options.e2eOnly) add("--e2e-only")
        addOption(this, "--pubkey", options.publicKey)
        if (options.noizDns) add("--noizdns")
        if (options.vayDns) add("--vaydns")
        addOption(this, "--e2e-concurrency", options.e2eConcurrency)
        addOption(this, "--e2e-timeout", options.e2eTimeoutMs)
        addOption(this, "--e2e-url", options.e2eUrl)
        addOption(this, "--e2e-threshold", options.e2eThreshold, allowZero = true)
        if (options.verify) add("--verify")
        addOption(this, "--prism-timeout", options.prismTimeoutMs)
        addOption(this, "--probes", options.probes)
        addOption(this, "--threshold", options.threshold)
        addOption(this, "--response-size", options.responseSize, allowZero = true)
        if (options.prefilter) add("--prefilter")
        addOption(this, "--max-query-size", options.maxQuerySize)
        add("--output")
        add(outputPath)
    }

    private fun addOption(args: MutableList<String>, name: String, value: String?) {
        value?.trim()?.takeIf { it.isNotEmpty() }?.let {
            args.add(name)
            args.add(it)
        }
    }

    private fun addOption(args: MutableList<String>, name: String, value: Int?, allowZero: Boolean = false) {
        val accepted = if (allowZero) value?.takeIf { it >= 0 } else value?.takeIf { it > 0 }
        accepted?.let {
            args.add(name)
            args.add(it.toString())
        }
    }

    private fun binaryFile(context: Context): File =
        File(context.applicationInfo.nativeLibraryDir, BINARY_NAME)

    fun isBridgeReady(timeoutMs: Long = 700L): Boolean {
        val host = currentBridgeHost
        val port = currentBridgePort
        val deadline = System.currentTimeMillis() + timeoutMs.coerceAtLeast(1L)
        do {
            if (probeSocksReady(host, port)) return true
            if (System.currentTimeMillis() < deadline) Thread.sleep(100)
        } while (System.currentTimeMillis() < deadline)
        return false
    }

    private fun waitForSocksReady(started: Process, timeoutMs: Long, host: String, port: Int): Boolean {
        LogUtil.i(AppConfig.TAG, "SlipNet stage=waiting_socks")
        val deadline = System.currentTimeMillis() + timeoutMs

        while (System.currentTimeMillis() < deadline) {
            if (!isAlive(started)) return false
            if (probeSocksReady(host, port) && isAlive(started)) return true
            Thread.sleep(100)
        }
        return false
    }

    private fun probeSocksReady(host: String, port: Int): Boolean = runCatching {
        Socket().use { socket ->
            socket.soTimeout = 500
            socket.connect(InetSocketAddress(host, port), 500)
            socket.getOutputStream().write(byteArrayOf(0x05, 0x01, 0x00))
            socket.getOutputStream().flush()

            val reply = ByteArray(2)
            val read = socket.getInputStream().read(reply)
            read == 2 && reply[0] == 0x05.toByte() && reply[1] != 0xff.toByte()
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
                    currentBridgeHost = AppConfig.LOOPBACK
                    currentBridgePort = AppConfig.PORT_SLIPNET.toInt()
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
