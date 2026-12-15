package com.v2ray.ang.root

import android.content.Context
import android.os.FileObserver
import android.util.AtomicFile
import com.v2ray.ang.AppConfig
import com.v2ray.ang.bypass.Zapret2ProfileDefinition
import com.v2ray.ang.bypass.Zapret2ProfileManager
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.util.LogUtil
import java.io.File
import java.io.RandomAccessFile
import java.util.UUID
import java.net.Inet4Address
import java.net.Inet6Address
import java.net.InetAddress
import java.util.Properties
import java.util.concurrent.atomic.AtomicLong

/**
 * Owns the Android Zapret2 nfqws2 process and its dedicated NFQUEUE rules.
 * Validation is complete before any root shell or native execution.
 */
object Zapret2RuntimeManager {
    private const val BINARY_NAME = "libzapret2_nfqws.so"
    private const val ASSET_LIB = "zapret2/zapret-lib.lua"
    private const val ASSET_ANTIDPI = "zapret2/zapret-antidpi.lua"
    private const val QUEUE_NUM = 300
    internal const val FWMARK = "0x40000000"
    private const val CHAIN = "V2APP_ZAPRET2"
    private const val STATE_FILE = "zapret2-state.properties"
    private const val STAGE_DIR = "zapret2-stage"

    data class StartResult(
        val success: Boolean,
        val message: String,
        val targetAddresses: List<String> = emptyList(),
        val port: Int = 0,
        val ownerId: String = "",
    )

    private data class ActiveState(
        val ownerId: String,
        val nodeId: String,
        val strategyId: String,
        val pid: Int,
        val binaryPath: String,
        val targetAddresses: List<String>,
        val port: Int,
    )

    @Volatile
    private var activeState: ActiveState? = null
    private var unexpectedExit: (() -> Unit)? = null
    private val monitorGeneration = AtomicLong(0)
    @Volatile
    private var exitObserver: FileObserver? = null

    @Synchronized
    fun start(
        context: Context,
        nodeId: String,
        node: ProfileItem,
        profile: Zapret2ProfileDefinition,
        ownedSourcePorts: Collection<Int> = emptyList(),
        testSession: Boolean = false,
        ownerId: String = "live:$nodeId:${profile.id}",
        replaceExisting: Boolean = true,
        onUnexpectedExit: (() -> Unit)? = null,
    ): StartResult {
        return withOwnerLock(context) {
            startLocked(context, nodeId, node, profile, ownedSourcePorts, testSession,
                ownerId, replaceExisting, onUnexpectedExit)
        }
    }

    private fun startLocked(
        context: Context,
        nodeId: String,
        node: ProfileItem,
        profile: Zapret2ProfileDefinition,
        ownedSourcePorts: Collection<Int> = emptyList(),
        testSession: Boolean = false,
        ownerId: String = "live:$nodeId:${profile.id}",
        replaceExisting: Boolean = true,
        onUnexpectedExit: (() -> Unit)? = null,
    ): StartResult {
        val validation = Zapret2ProfileManager.validate(profile)
        if (!validation.success) return StartResult(false, validation.message)

        val sourceValidation = Zapret2ProfileManager.validateOwnedSourcePorts(ownedSourcePorts, testSession)
        if (!sourceValidation.success) return StartResult(false, sourceValidation.message)

        if (!RootManager.isRootAvailable(forceRefresh = true)) {
            return StartResult(false, "Zapret2 requires root access.")
        }

        val binary = File(context.applicationInfo.nativeLibraryDir, BINARY_NAME)
        if (!binary.isFile) {
            return StartResult(false, "Zapret2 runtime is not packaged for this device ABI.")
        }

        val port = when (profile.portMode) {
            "fixed" -> profile.fixedPort
            else -> node.serverPort?.toIntOrNull()
        } ?: return StartResult(false, "Zapret2 destination port is invalid.")
        if (port !in 1..65535) return StartResult(false, "Zapret2 destination port is invalid.")

        val targets = resolveTargetAddresses(node.server, profile.addressFamily)
        if (targets.isEmpty()) {
            return StartResult(false, "Zapret2 could not resolve a compatible destination address.")
        }

        val stage = runCatching { stageLuaAssets(context) }.getOrElse {
            LogUtil.e(AppConfig.TAG, "Zapret2 failed to stage Lua assets", it)
            return StartResult(false, "Zapret2 Lua runtime assets are unavailable.")
        }

        if (replaceExisting) {
            stopLocked(context)
        } else {
            val persisted = readState(context)
            if (persisted != null && isPersistedOwnerAlive(context, persisted)) {
                return StartResult(false, "Zapret2 is already owned by another live/test session.")
            }
            if (persisted != null) {
                cleanupPersistedState(context, binary.absolutePath)
            }
        }

        val generation = monitorGeneration.incrementAndGet()
        val appUid = context.applicationInfo.uid
        val runtimeDir = "/data/local/tmp/v2app-zapret2-$appUid"
        val pidFile = "$runtimeDir/nfqws2.pid"
        val logFile = "$runtimeDir/nfqws2.log"
        val exitFile = File(context.filesDir, "${AppConfig.ROOT_RUNTIME_DIR}/zapret2-exit-${UUID.randomUUID()}").absolutePath
        val runtimeLuaLib = "$runtimeDir/zapret-lib.lua"
        val runtimeLuaAnti = "$runtimeDir/zapret-antidpi.lua"
        val strategyArgs = Zapret2ProfileManager.buildStrategyArguments(profile)
        val sourcePorts = ownedSourcePorts.distinct().sorted()

        val script = buildStartScript(
            binaryPath = binary.absolutePath,
            stagedLuaLib = stage.first.absolutePath,
            stagedLuaAnti = stage.second.absolutePath,
            runtimeDir = runtimeDir,
            runtimeLuaLib = runtimeLuaLib,
            runtimeLuaAnti = runtimeLuaAnti,
            pidFile = pidFile,
            logFile = logFile,
            exitFile = exitFile,
            targets = targets,
            port = port,
            l7 = profile.l7,
            strategyArgs = strategyArgs,
            sourcePorts = sourcePorts,
        )

        LogUtil.i(AppConfig.TAG, "Zapret2 stage=starting strategy=${profile.id}")
        val result = RootShell.runScript(context, "zapret2_start.sh", script)
        if (!result.success) {
            cleanupRules(context)
            val stage = result.output.lineSequence().firstOrNull { it.startsWith("V2APP_ZAPRET_ERROR") }.orEmpty()
            val detail = com.v2ray.ang.bypass.ProfilePresentation.diagnostic(result.output)
            LogUtil.e(AppConfig.TAG, "Zapret2 root setup failed: $stage\n$detail")
            return StartResult(false, "Zapret2 root setup failed: $stage\n$detail")
        }

        val pid = result.output.lineSequence()
            .map { it.trim() }
            .firstOrNull { it.startsWith("V2APP_NFQWS_PID=") }
            ?.substringAfter('=')
            ?.toIntOrNull()
            ?: run {
                cleanupRules(context)
                return StartResult(false, "Zapret2 runtime did not report process ownership.")
            }

        val state = ActiveState(
            ownerId = ownerId,
            nodeId = nodeId,
            strategyId = profile.id,
            pid = pid,
            binaryPath = binary.absolutePath,
            targetAddresses = targets,
            port = port,
        )
        activeState = state
        unexpectedExit = onUnexpectedExit
        writeState(context, state)
        startExitMonitor(context, generation, exitFile, state)
        LogUtil.i(AppConfig.TAG, "Zapret2 stage=active strategy=${profile.id}")
        return StartResult(true, "OK", targets, port, ownerId)
    }

    @Synchronized
    fun stop(context: Context, ownerId: String? = null) {
        withOwnerLock(context) { stopLocked(context, ownerId) }
    }

    /** Persisted ownership wins over another process's stale in-memory test state. */
    internal fun mayStopOwner(requestedOwner: String?, persistedOwner: String?): Boolean =
        requestedOwner == null || requestedOwner == persistedOwner

    private inline fun <T> withOwnerLock(context: Context, action: () -> T): T {
        val file = File(context.filesDir, "${AppConfig.ROOT_RUNTIME_DIR}/zapret2-owner.lock")
        file.parentFile?.mkdirs()
        return RandomAccessFile(file, "rw").use { handle ->
            handle.channel.lock().use { action() }
        }
    }

    private fun stopLocked(context: Context, ownerId: String? = null) {
        val state = activeState
        val persisted = readState(context)
        if (state == null && persisted == null) return

        val persistedOwner = persisted?.getProperty("ownerId")
        if (!mayStopOwner(ownerId, persistedOwner)) {
            return
        }

        monitorGeneration.incrementAndGet()
        stopExitMonitor()
        unexpectedExit = null
        activeState = null

        val pid = persisted?.getProperty("pid")?.toIntOrNull() ?: state?.pid
        val binaryPath = persisted?.getProperty("binaryPath") ?: state?.binaryPath
        RootShell.runScript(context, "zapret2_stop.sh", buildStopScript(pid, binaryPath))
        clearState(context)
        LogUtil.i(AppConfig.TAG, "Zapret2 stage=inactive")
    }

    fun isRunning(): Boolean = activeState != null

    fun activeStrategyId(): String? = activeState?.strategyId

    fun ownsRoute(nodeId: String, strategyId: String): Boolean {
        val state = activeState ?: return false
        return state.nodeId == nodeId && state.strategyId == strategyId
    }

    internal fun buildNfqueueRules(
        targets: List<String>,
        port: Int,
        sourcePorts: List<Int>,
    ): List<String> {
        require(port in 1..65535)
        require(targets.isNotEmpty())
        val sourceValidation = Zapret2ProfileManager.validateOwnedSourcePorts(sourcePorts, false)
        require(sourceValidation.success) { sourceValidation.message }

        return buildList {
            targets.forEach { target ->
                val tool = if (target.contains(':')) "ip6tables" else "iptables"
                if (sourcePorts.isEmpty()) {
                    add("$tool -t mangle -A $CHAIN -p tcp -d ${shellQuote(target)} --dport $port -m mark ! --mark $FWMARK/$FWMARK -j NFQUEUE --queue-num $QUEUE_NUM --queue-bypass")
                } else {
                    sourcePorts.forEach { sport ->
                        add("$tool -t mangle -A $CHAIN -p tcp -d ${shellQuote(target)} --dport $port --sport $sport -m mark ! --mark $FWMARK/$FWMARK -j NFQUEUE --queue-num $QUEUE_NUM --queue-bypass")
                    }
                }
            }
        }
    }

    private fun resolveTargetAddresses(server: String?, addressFamily: String): List<String> {
        if (server.isNullOrBlank()) return emptyList()
        return runCatching {
            InetAddress.getAllByName(server)
                .filter { address ->
                    when (addressFamily) {
                        "ipv4" -> address is Inet4Address
                        "ipv6" -> address is Inet6Address
                        else -> address is Inet4Address || address is Inet6Address
                    }
                }
                .map { it.hostAddress.substringBefore('%') }
                .distinct()
        }.getOrDefault(emptyList())
    }

    private fun stageLuaAssets(context: Context): Pair<File, File> {
        val dir = File(context.filesDir, "${AppConfig.ROOT_RUNTIME_DIR}/$STAGE_DIR").apply { mkdirs() }
        val lib = File(dir, "zapret-lib.lua")
        val anti = File(dir, "zapret-antidpi.lua")
        context.assets.open(ASSET_LIB).use { input ->
            lib.outputStream().use { output -> input.copyTo(output) }
        }
        context.assets.open(ASSET_ANTIDPI).use { input ->
            anti.outputStream().use { output -> input.copyTo(output) }
        }
        return lib to anti
    }

    internal fun buildStartScript(
        binaryPath: String,
        stagedLuaLib: String,
        stagedLuaAnti: String,
        runtimeDir: String,
        runtimeLuaLib: String,
        runtimeLuaAnti: String,
        pidFile: String,
        logFile: String,
        exitFile: String,
        targets: List<String>,
        port: Int,
        l7: String,
        strategyArgs: List<String>,
        sourcePorts: List<Int>,
    ): String {
        val nfqArgs = buildList {
            add("--qnum=$QUEUE_NUM")
            // nfqws defaults to nobody even without --uid; Android rawsend needs UID 0.
            add("--uid=0")
            add("--fwmark=$FWMARK")
            add("--lua-init=@$runtimeLuaLib")
            add("--lua-init=@$runtimeLuaAnti")
            add("--filter-tcp=$port")
            add("--filter-l7=$l7")
            addAll(strategyArgs)
        }.joinToString(" ") { shellQuote(it) }

        val rules = buildNfqueueRules(targets, port, sourcePorts)
        val failureCleanup = buildString {
            appendLine("CODE=\$?")
            appendLine("if [ \"\$CODE\" -ne 0 ]; then")
            appendLine("set +e")
            appendLine("echo V2APP_ZAPRET_ERROR stage=\$STAGE exit=\$CODE pid=\$PID")
            appendLine(cleanupRulesScript())
            appendLine("if [ -n \"\$PID\" ] && [ \"\$(readlink /proc/\$PID/exe 2>/dev/null)\" = \"\$BIN\" ]; then")
            appendLine("kill \"\$PID\" 2>/dev/null")
            appendLine("i=0; while [ \$i -lt 10 ] && kill -0 \"\$PID\" 2>/dev/null; do sleep 0.1; i=\$((i+1)); done")
            appendLine("kill -0 \"\$PID\" 2>/dev/null && kill -9 \"\$PID\" 2>/dev/null")
            appendLine("fi")
            appendLine("[ -n \"\$WATCHER_PID\" ] && kill \"\$WATCHER_PID\" 2>/dev/null || true")
            appendLine("tail -n 12 ${shellQuote(logFile)} 2>/dev/null || true")
            appendLine("fi")
            appendLine("exit \"\$CODE\"")
        }
        return buildString {
            appendLine("set -eu")
            appendLine("RUNTIME=${shellQuote(runtimeDir)}")
            appendLine("BIN=${shellQuote(binaryPath)}")
            appendLine("WATCHER=\"\$RUNTIME/nfqws-watch.sh\"")
            appendLine("PID=''")
            appendLine("WATCHER_PID=''")
            appendLine("STAGE=runtime-files")
            appendLine("trap ${shellQuote(failureCleanup)} EXIT")
            appendLine("trap 'exit 143' TERM")
            appendLine("mkdir -p \"\$RUNTIME\"")
            appendLine("cp ${shellQuote(stagedLuaLib)} ${shellQuote(runtimeLuaLib)}")
            appendLine("cp ${shellQuote(stagedLuaAnti)} ${shellQuote(runtimeLuaAnti)}")
            appendLine("chmod 755 \"\$RUNTIME\"")
            appendLine("chmod 644 ${shellQuote(runtimeLuaLib)} ${shellQuote(runtimeLuaAnti)}")
            appendLine("cat > \"\$WATCHER\" <<'V2APP_ZAPRET_WATCHER'")
            appendLine("#!/system/bin/sh")
            appendLine("BIN=\"\$1\"")
            appendLine("PIDFILE=\"\$2\"")
            appendLine("LOGFILE=\"\$3\"")
            appendLine("EXITFILE=\"\$4\"")
            appendLine("shift 4")
            appendLine("\"\$BIN\" \"\$@\" >\"\$LOGFILE\" 2>&1 &")
            appendLine("CHILD=\$!")
            appendLine("echo \"\$CHILD\" > \"\$PIDFILE\"")
            appendLine("wait \"\$CHILD\"")
            appendLine("CODE=\$?")
            appendLine("echo exited > \"\$EXITFILE\"")
            appendLine("chmod 644 \"\$EXITFILE\"")
            appendLine("exit \"\$CODE\"")
            appendLine("V2APP_ZAPRET_WATCHER")
            appendLine("chmod 700 \"\$WATCHER\"")
            appendLine("rm -f ${shellQuote(pidFile)} ${shellQuote(exitFile)}")
            appendLine(cleanupRulesScript())
            appendLine("STAGE=nfqws-start")
            appendLine("nohup \"\$WATCHER\" \"\$BIN\" ${shellQuote(pidFile)} ${shellQuote(logFile)} ${shellQuote(exitFile)} $nfqArgs >/dev/null 2>&1 &")
            appendLine("WATCHER_PID=\$!")
            appendLine("i=0; while [ \$i -lt 40 ] && [ ! -s ${shellQuote(pidFile)} ]; do sleep 0.05; i=\$((i+1)); done")
            appendLine("PID=\$(cat ${shellQuote(pidFile)} 2>/dev/null || true)")
            appendLine("[ -n \"\$PID\" ] && kill -0 \"\$PID\" 2>/dev/null || { tail -n 20 ${shellQuote(logFile)} 2>/dev/null || true; exit 1; }")
            appendLine("STAGE=iptables-v4")
            appendLine("iptables -t mangle -N $CHAIN 2>/dev/null || true")
            appendLine("iptables -t mangle -F $CHAIN")
            appendLine("iptables -t mangle -C OUTPUT -j $CHAIN 2>/dev/null || iptables -t mangle -I OUTPUT 1 -j $CHAIN")
            if (targets.any { it.contains(':') }) {
                appendLine("STAGE=iptables-v6")
                appendLine("ip6tables -t mangle -N $CHAIN 2>/dev/null || true")
                appendLine("ip6tables -t mangle -F $CHAIN")
                appendLine("ip6tables -t mangle -C OUTPUT -j $CHAIN 2>/dev/null || ip6tables -t mangle -I OUTPUT 1 -j $CHAIN")
            }
            appendLine("STAGE=nfqueue-rules")
            rules.forEach(::appendLine)
            appendLine("kill -0 \"\$PID\" 2>/dev/null || { tail -n 12 ${shellQuote(logFile)}; exit 1; }")
            appendLine("echo V2APP_NFQWS_PID=\$PID")
        }
    }

    private fun buildStopScript(pid: Int?, binaryPath: String?): String = buildString {
        appendLine("set +e")
        appendLine(cleanupRulesScript())
        if (pid != null && binaryPath != null) {
            appendLine("PID=$pid")
            appendLine("BIN=${shellQuote(binaryPath)}")
            appendLine("ACTUAL=\$(readlink /proc/\$PID/exe 2>/dev/null)")
            appendLine("[ \"\$ACTUAL\" = \"\$BIN\" ] && kill \"\$PID\" 2>/dev/null")
            appendLine("i=0; while [ \$i -lt 10 ] && kill -0 \"\$PID\" 2>/dev/null; do sleep 0.1; i=\$((i+1)); done")
            appendLine("[ \"\$ACTUAL\" = \"\$BIN\" ] && kill -9 \"\$PID\" 2>/dev/null || true")
        }
    }

    private fun isPersistedOwnerAlive(context: Context, persisted: Properties): Boolean {
        val pid = persisted.getProperty("pid")?.toIntOrNull() ?: return false
        val binaryPath = persisted.getProperty("binaryPath")?.takeIf { it.isNotBlank() } ?: return false
        val probe = RootShell.runScript(
            context,
            "zapret2_owner_probe.sh",
            buildString {
                appendLine("set +e")
                appendLine("PID=$pid")
                appendLine("BIN=${shellQuote(binaryPath)}")
                appendLine("ACTUAL=\$(readlink /proc/\$PID/exe 2>/dev/null)")
                appendLine("if [ \"\$ACTUAL\" = \"\$BIN\" ] && kill -0 \"\$PID\" 2>/dev/null; then echo V2APP_OWNER_ALIVE=1; fi")
            },
        )
        return probe.output.lineSequence().any { it.trim() == "V2APP_OWNER_ALIVE=1" }
    }

    private fun cleanupPersistedState(context: Context, binaryPath: String) {
        val persisted = readState(context) ?: return
        val pid = persisted.getProperty("pid")?.toIntOrNull()
        val path = persisted.getProperty("binaryPath") ?: binaryPath
        RootShell.runScript(context, "zapret2_recover.sh", buildStopScript(pid, path))
        clearState(context)
    }

    private fun cleanupRules(context: Context) {
        RootShell.runScript(context, "zapret2_rules_cleanup.sh", "set +e\n" + cleanupRulesScript())
    }

    private fun cleanupRulesScript(): String = buildString {
        appendLine("iptables -t mangle -D OUTPUT -j $CHAIN 2>/dev/null || true")
        appendLine("iptables -t mangle -F $CHAIN 2>/dev/null || true")
        appendLine("iptables -t mangle -X $CHAIN 2>/dev/null || true")
        appendLine("ip6tables -t mangle -D OUTPUT -j $CHAIN 2>/dev/null || true")
        appendLine("ip6tables -t mangle -F $CHAIN 2>/dev/null || true")
        appendLine("ip6tables -t mangle -X $CHAIN 2>/dev/null || true")
    }

    private fun startExitMonitor(context: Context, generation: Long, rootExitFile: String, state: ActiveState) {
        stopExitMonitor()
        val marker = File(rootExitFile)
        val parent = marker.parentFile ?: return
        parent.mkdirs()

        fun notifyIfExited() {
            if (!marker.isFile) return
            val callback = synchronized(this) {
                if (monitorGeneration.get() != generation || activeState !== state) null
                else {
                    activeState = null
                    val cb = unexpectedExit
                    unexpectedExit = null
                    cb
                }
            }
            if (callback != null) {
                stopExitMonitor()
                LogUtil.e(AppConfig.TAG, "Zapret2 process exited unexpectedly strategy=${state.strategyId}")
                callback.invoke()
            }
        }

        if (marker.isFile) {
            notifyIfExited()
            return
        }

        val observer = object : FileObserver(
            parent.absolutePath,
            FileObserver.CREATE or FileObserver.MOVED_TO or FileObserver.CLOSE_WRITE,
        ) {
            override fun onEvent(event: Int, path: String?) {
                if (path == marker.name && monitorGeneration.get() == generation) {
                    notifyIfExited()
                }
            }
        }
        exitObserver = observer
        observer.startWatching()

        // Close the registration race if the root watcher wrote the marker just before inotify armed.
        notifyIfExited()
    }

    private fun stopExitMonitor() {
        exitObserver?.stopWatching()
        exitObserver = null
    }

    private fun stateFile(context: Context) =
        AtomicFile(File(context.filesDir, "${AppConfig.ROOT_RUNTIME_DIR}/$STATE_FILE"))

    private fun writeState(context: Context, state: ActiveState) {
        val atomic = stateFile(context)
        atomic.baseFile.parentFile?.mkdirs()
        val output = atomic.startWrite()
        try {
            Properties().apply {
                setProperty("ownerId", state.ownerId)
                setProperty("nodeId", state.nodeId)
                setProperty("strategyId", state.strategyId)
                setProperty("pid", state.pid.toString())
                setProperty("binaryPath", state.binaryPath)
                setProperty("port", state.port.toString())
                setProperty("targets", state.targetAddresses.joinToString(","))
            }.store(output, null)
            atomic.finishWrite(output)
        } catch (e: Exception) {
            atomic.failWrite(output)
            throw e
        }
    }

    private fun readState(context: Context): Properties? {
        val atomic = stateFile(context)
        if (!atomic.baseFile.isFile) return null
        return runCatching {
            Properties().apply { atomic.openRead().use { input -> load(input) } }
        }.getOrNull()
    }

    private fun clearState(context: Context) {
        val atomic = stateFile(context)
        atomic.baseFile.delete()
        File(atomic.baseFile.path + ".bak").delete()
    }

    private fun shellQuote(value: String): String = "'" + value.replace("'", "'\\''") + "'"
}
