package com.v2ray.ang.core

import android.app.Activity
import android.app.Service
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.net.ConnectivityManager
import android.os.Build
import android.os.ParcelFileDescriptor
import android.system.OsConstants
import android.util.AtomicFile
import java.io.File
import com.v2ray.ang.util.JsonUtil
import com.v2ray.ang.dto.ConfigResult
import androidx.core.content.ContextCompat
import com.v2ray.ang.AppConfig
import com.v2ray.ang.bypass.ConnectionRouteState
import com.v2ray.ang.bypass.ConnectionStrategyManager
import com.v2ray.ang.bypass.ProfilePresentation
import com.v2ray.ang.bypass.RouteSwitchGuard
import com.v2ray.ang.bypass.Zapret2ProfileDefinition
import com.v2ray.ang.bypass.RuntimeRoute
import com.v2ray.ang.bypass.Zapret2ProfileManager
import com.v2ray.ang.contracts.IDialerService
import com.v2ray.ang.contracts.ServiceControl
import com.v2ray.ang.dto.ConnectionTestResult
import com.v2ray.ang.dto.OutboundTrafficStat
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.BrowserDialerMode
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.extension.delay
import com.v2ray.ang.extension.isNotNullEmpty
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.handler.NotificationManager
import com.v2ray.ang.handler.SettingsManager
import com.v2ray.ang.handler.SpeedtestManager
import com.v2ray.ang.helper.MessageHelper
import com.v2ray.ang.root.Zapret2RuntimeManager
import com.v2ray.ang.root.RootProxyManager
import com.v2ray.ang.service.CoreRootService
import com.v2ray.ang.service.DialerNativeService
import com.v2ray.ang.service.DialerWebviewService
import com.v2ray.ang.service.NetworkMonitor
import com.v2ray.ang.util.LogUtil
import com.v2ray.ang.util.Utils
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.cancelChildren
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import libv2ray.CoreCallbackHandler
import libv2ray.CoreController
import libv2ray.ProcessFinder
import java.lang.ref.SoftReference
import java.net.InetSocketAddress
import java.net.Proxy
import java.util.concurrent.TimeUnit
import okhttp3.OkHttpClient
import okhttp3.Request

object CoreServiceManager {

    private val coreController: CoreController = CoreNativeManager.newCoreController(CoreCallback())
    private val mMsgReceive = ReceiveMessageHandler()
    private var currentConfig: ProfileItem? = null
    private val switchGuard = RouteSwitchGuard()
    private val coreMutationLock = Any()
    @Volatile private var stopping = true
    private val operationScope = CoroutineScope(SupervisorJob() + Dispatchers.IO)
    private data class AcceptedRoute(
        val route: RuntimeRoute,
        val profile: ProfileItem,
        val zapretProfile: Zapret2ProfileDefinition?,
        val renderedConfig: String,
        val mode: String,
        val ipv6: Boolean = false,
    )
    @Volatile private var acceptedRoute: AcceptedRoute? = null
    @Volatile private var activeRootIpv6: Boolean? = null
    private var processFinder: XrayProcessFinder? = null
    private var browserDialer: IDialerService? = null
    private var networkMonitor: NetworkMonitor? = null
    private val connectionTestScope = CoroutineScope(SupervisorJob() + Dispatchers.IO)

    @Volatile
    private var isReloading = false

    /** Tun descriptor the core was started with, null in the proxy only and root run modes. */
    private var currentVpnInterface: ParcelFileDescriptor? = null

    var serviceControl: SoftReference<ServiceControl>? = null
        set(value) {
            field = value
            val service = value?.get()?.getService()
            CoreNativeManager.initCoreEnv(service)
            if (service != null && processFinder == null && Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                processFinder = XrayProcessFinder(service)
                coreController.registerProcessFinder(processFinder)
            }
        }

    /**
     * Checks if the V2Ray service is running.
     * @return True if the service is running, false otherwise.
     */
    fun isRunning() = coreController.isRunning

    fun isRouteRunning(nodeId: String, strategyId: String): Boolean {
        val route = ConnectionRouteState.currentRoute() ?: return false
        if (route.nodeId != nodeId || route.strategyId != strategyId || !isRunning()) return false
        if (route.requiresSlipNet && !SlipNetRuntimeManager.isRunning()) return false
        if (route.requiresZapret2 && !Zapret2RuntimeManager.ownsRoute(nodeId, strategyId)) return false
        return true
    }

    /**
     * Gets the name of the currently running server.
     * @return The name of the running server.
     */
    fun getRunningServerName() = currentConfig?.let(ProfilePresentation::name).orEmpty()

    /**
     * Refer to the official documentation for [registerReceiver](https://developer.android.com/reference/androidx/core/content/ContextCompat#registerReceiver(android.content.Context,android.content.BroadcastReceiver,android.content.IntentFilter,int):
     * `registerReceiver(Context, BroadcastReceiver, IntentFilter, int)`.
     * Starts the V2Ray core service.
     */
    /** Capture ownership before scheduling, so stop can invalidate a queued cold start. */
    fun startCoreLoopAsync(onAccepted: () -> Unit = {}, onFailure: () -> Unit): Job {
        stopping = false
        val token = switchGuard.begin()
        return operationScope.launch {
            ensureActive()
            if (startCoreLoop(null, token)) {
                ensureActive()
                if (!stopping && switchGuard.owns(token)) onAccepted()
            } else {
                ensureActive()
                if (!stopping && switchGuard.owns(token)) onFailure()
            }
        }
    }

    fun cancelPendingStart() {
        stopping = true
        switchGuard.invalidate()
        operationScope.coroutineContext.cancelChildren()
        connectionTestScope.coroutineContext.cancelChildren()
    }

    fun startCoreLoop(vpnInterface: ParcelFileDescriptor?): Boolean = startCoreLoop(vpnInterface, null)

    private fun startCoreLoop(vpnInterface: ParcelFileDescriptor?, queuedToken: Long?): Boolean {
        if (isRunning()) {
            LogUtil.w(AppConfig.TAG, "StartCore-Manager: Core already running")
            return false
        }

        val service = getService()
        if (service == null) {
            LogUtil.e(AppConfig.TAG, "StartCore-Manager: Service is null")
            return false
        }

        val token = if (queuedToken != null) {
            if (stopping || !switchGuard.owns(queuedToken)) return false
            queuedToken
        } else {
            stopping = false
            switchGuard.begin()
        }
        val expectedSelection = MmkvManager.getSelectServer()
        val expectedIntent = selectionIntent(expectedSelection)
        val previous = readAcceptedRoute(service)?.takeIf { it.mode == runtimeMode() }
        try {
            doStartCoreLoop(service, vpnInterface, token, expectedSelection)
            return true
        } catch (e: Exception) {
            if (!switchGuard.owns(token)) return false
            stopCandidate(service)
            RuntimeJournal.record(service, "startup_rejected", expectedSelection.orEmpty())
            if (previous != null && switchGuard.mayRestore(token, expectedSelection, MmkvManager.getSelectServer()) &&
                expectedIntent == selectionIntent(MmkvManager.getSelectServer())) {
                val restored = runCatching {
                    launchCore(service, vpnInterface, restore = previous, token = token, expectedSelection = expectedSelection)
                    startNetworkMonitor(service)
                    RuntimeJournal.record(service, "crash_rollback_accepted", previous.route.nodeId, previous.route.strategyId)
                }.isSuccess
                if (restored) return true
                if (switchGuard.owns(token)) stopCandidate(service)
            }
            LogUtil.e(AppConfig.TAG, "StartCore-Manager: candidate startup failed", e)
            MessageHelper.sendMsg2UI(service, AppConfig.MSG_STATE_START_FAILURE, "Route startup failed.")
            NotificationManager.cancelNotification()
            return false
        }
    }

    @Throws(Exception::class)
    private fun doStartCoreLoop(service: Service, vpnInterface: ParcelFileDescriptor?, token: Long, expectedSelection: String?) {
        val mFilter = IntentFilter(AppConfig.BROADCAST_ACTION_SERVICE)
        mFilter.addAction(Intent.ACTION_SCREEN_ON)
        mFilter.addAction(Intent.ACTION_SCREEN_OFF)
        mFilter.addAction(Intent.ACTION_USER_PRESENT)
        ContextCompat.registerReceiver(service, mMsgReceive, mFilter, Utils.receiverFlags())

        currentVpnInterface = vpnInterface
        launchCore(service, vpnInterface, token = token, expectedSelection = expectedSelection)
        startNetworkMonitor(service)
    }

    @Throws(Exception::class)
    private fun launchCore(
        service: Service,
        vpnInterface: ParcelFileDescriptor?,
        isReload: Boolean = false,
        restore: AcceptedRoute? = null,
        token: Long = switchGuard.begin(),
        expectedSelection: String? = MmkvManager.getSelectServer(),
    ) {
        check(!stopping && switchGuard.mayRestore(token, expectedSelection, MmkvManager.getSelectServer())) { "Route request superseded" }
        val guid = restore?.route?.nodeId ?: expectedSelection ?: error("No server selected")
        val config = restore?.profile?.copy() ?: MmkvManager.decodeServerConfig(guid) ?: error("Failed to decode server config")
        val strategyId = restore?.route?.strategyId ?: ConnectionStrategyManager.getPreferredStrategyId(guid, config)
        val isSlipNet = config.configType == EConfigType.SLIPNET
        val zapretProfile = restore?.zapretProfile ?: Zapret2ProfileManager.find(strategyId)
        val requiresZapret2 = zapretProfile != null

        ConnectionRouteState.clearLive()
        RuntimeJournal.record(service, "starting", guid, strategyId)

        synchronized(coreMutationLock) {
            check(!stopping && switchGuard.owns(token)) { "Route preparation cancelled" }
            if (isSlipNet) {
                LogUtil.i(AppConfig.TAG, "SlipNet stage=starting_slipnet")
                val slipNetStart = SlipNetRuntimeManager.start(service, config) {
                    if (!switchGuard.owns(token)) return@start
                    ConnectionRouteState.clearLive()
                    if (isRunning()) {
                        LogUtil.e(AppConfig.TAG, "SlipNet route invalidated by runtime exit")
                        serviceControl?.get()?.stopService()
                    }
                }
                if (!slipNetStart.success) {
                    error(slipNetStart.message.ifBlank { "SlipNet failed to start" })
                }
                LogUtil.i(AppConfig.TAG, "SlipNet stage=socks_ready")
            } else {
                SlipNetRuntimeManager.stop()
            }

            if (requiresZapret2) {
                LogUtil.i(AppConfig.TAG, "Zapret2 stage=starting strategy=$strategyId")
                val zapretStart = Zapret2RuntimeManager.start(
                    context = service,
                    nodeId = guid,
                    node = config,
                    profile = zapretProfile,
                    ownerId = "live:$guid:$strategyId",
                    replaceExisting = true,
                ) {
                    if (!switchGuard.owns(token)) return@start
                    ConnectionRouteState.clearLive()
                    if (isRunning()) {
                        LogUtil.e(AppConfig.TAG, "Zapret2 route invalidated by runtime exit")
                        serviceControl?.get()?.stopService()
                    }
                }
                if (!zapretStart.success) {
                    error(zapretStart.message.ifBlank { "Zapret2 failed to start" })
                }
            } else {
                Zapret2RuntimeManager.stop(service)
            }
        }

        LogUtil.i(AppConfig.TAG, "StartCore-Manager: Starting core loop for ${ProfilePresentation.name(config)} strategy=$strategyId")
        if (isSlipNet) LogUtil.i(AppConfig.TAG, "SlipNet stage=starting_xray")
        val result = restore?.let { ConfigResult(true, guid, it.renderedConfig) }
            ?: CoreConfigManager.getV2rayConfig(service, guid)
        if (!result.status) {
            error(result.errorMessage.ifBlank { "Failed to get V2Ray config" })
        }

        currentConfig = config
        var tunFd = vpnInterface?.fd ?: 0
        val dialerMode = BrowserDialerMode.from(config.browserDialerMode)
        val dialerAddr = if (dialerMode != null) {
            "127.0.0.1:${Utils.findRandomFreePort()}"
        } else {
            ""
        }
        if (SettingsManager.isUsingHevTun()) {
            tunFd = 0
        }

        NotificationManager.showNotification(currentConfig)
        if (dialerAddr.isNotNullEmpty()) {
            CoreNativeManager.reconcileBrowserDialer(dialerAddr)
        }
        val rendered = restore?.renderedConfig ?: result.content
        synchronized(coreMutationLock) {
            check(!stopping && switchGuard.owns(token)) { "Route request cancelled" }
            coreController.startLoop(rendered, tunFd)
        }

        if (!isRunning()) {
            error("Core failed to start")
        }
        if (isSlipNet && !SlipNetRuntimeManager.isRunning()) {
            error("SlipNet exited during core startup")
        }
        if (requiresZapret2 && !Zapret2RuntimeManager.ownsRoute(guid, strategyId)) {
            error("Zapret2 exited during core startup")
        }

        if (browserDialer != null) {
            browserDialer!!.stop()
            browserDialer = null
        }
        when (dialerMode) {
            BrowserDialerMode.OKHTTP -> {
                browserDialer = DialerNativeService()
                browserDialer!!.start(service, dialerAddr)
            }

            BrowserDialerMode.WEBVIEW -> {
                browserDialer = DialerWebviewService()
                browserDialer!!.start(service, dialerAddr)
            }

            else -> {}
        }

        if (shouldExpectLocalSocks() && !waitForCoreSocksReady()) {
            error("Core SOCKS endpoint did not become ready")
        }

        // A root route is live only after its TUN, rules and helper are installed.
        // A changed Direct IPv6 condition must recreate root capture, including rollback.
        val routeIpv6 = restore?.ipv6 ?: MmkvManager.decodeSettingsBool(AppConfig.PREF_IPV6_ENABLED)
        if (service is CoreRootService && (!isReload || activeRootIpv6 != routeIpv6)) {
            check(!stopping && switchGuard.owns(token)) { "Root setup cancelled" }
            activeRootIpv6 = null
            check(RootProxyManager.start(service, routeIpv6)) { "Root networking acceptance failed" }
            activeRootIpv6 = routeIpv6
        }

        // Validate the exact final runtime path only after root capture is installed. Using the
        // local SOCKS listener catches outbound failures that an internal core delay probe can miss.
        val acceptedDelay = validateCurrentEgress()
        if (acceptedDelay < 0) {
            error("Final live SOCKS egress acceptance failed")
        }

        check(!stopping && switchGuard.mayRestore(token, expectedSelection, MmkvManager.getSelectServer())) { "Route request superseded" }
        if (restore == null) {
            check(MmkvManager.decodeServerConfig(guid)?.duplicateIdentity() == config.duplicateIdentity()) { "Profile changed during acceptance" }
            check(ConnectionStrategyManager.getPreferredStrategyId(guid, config) == strategyId) { "Strategy changed during acceptance" }
        }
        check(switchGuard.publishIfOwned(token) {
            check(!stopping) { "Route stopped before publication" }
            ConnectionRouteState.markLive(
                RuntimeRoute(
                    nodeId = guid,
                    strategyId = strategyId,
                    requiresSlipNet = isSlipNet,
                    requiresZapret2 = requiresZapret2,
                ),
            )
            if (isSlipNet) LogUtil.i(AppConfig.TAG, "SlipNet stage=active")
            acceptedRoute = AcceptedRoute(requireNotNull(ConnectionRouteState.currentRoute()), config.copy(), zapretProfile, rendered, runtimeMode(), routeIpv6)
            writeAcceptedRoute(service, requireNotNull(acceptedRoute))
            RuntimeJournal.record(service, "accepted", guid, strategyId)
        }) { "Route request superseded before publication" }
        if (requiresZapret2) LogUtil.i(AppConfig.TAG, "Zapret2 stage=accepted strategy=$strategyId")

        if (!isReload) {
            MessageHelper.sendMsg2UI(service, AppConfig.MSG_STATE_START_SUCCESS, "")
        }
        NotificationManager.startSpeedNotification()
        LogUtil.i(AppConfig.TAG, "StartCore-Manager: Route accepted strategy=$strategyId egress_delay_ms=$acceptedDelay")
    }

    private fun shouldExpectLocalSocks(): Boolean {
        val forcedByHev = SettingsManager.isVpnMode() && SettingsManager.isUsingHevTun()
        val forcedByRoot = SettingsManager.isRootMode() ||
            MmkvManager.decodeSettingsBool(AppConfig.PREF_ROOT_LAN_SHARING)
        return forcedByHev || forcedByRoot ||
            MmkvManager.decodeSettingsBool(AppConfig.PREF_ENABLE_LOCAL_PROXY, true)
    }

    private fun waitForCoreSocksReady(timeoutMs: Long = 10_000L): Boolean {
        val deadline = System.currentTimeMillis() + timeoutMs
        val port = SettingsManager.getSocksPort()
        while (System.currentTimeMillis() < deadline) {
            try {
                java.net.Socket().use { socket ->
                    socket.soTimeout = 700
                    socket.connect(InetSocketAddress(AppConfig.LOOPBACK, port), 700)
                    socket.getOutputStream().apply {
                        write(byteArrayOf(0x05, 0x02, 0x00, 0x02))
                        flush()
                    }
                    val reply = ByteArray(2)
                    val read = socket.getInputStream().read(reply)
                    if (read == 2 && reply[0] == 0x05.toByte() && reply[1] != 0xff.toByte()) {
                        return true
                    }
                }
            } catch (_: Exception) {
                // Retry until the bounded readiness deadline.
            }
            Thread.sleep(100)
        }
        return false
    }

    private fun validateCurrentEgress(): Long {
        val proxy = Proxy(
            Proxy.Type.SOCKS,
            InetSocketAddress(AppConfig.LOOPBACK, SettingsManager.getSocksPort()),
        )
        val client = OkHttpClient.Builder()
            .proxy(proxy)
            .connectTimeout(5, TimeUnit.SECONDS)
            .readTimeout(5, TimeUnit.SECONDS)
            .callTimeout(7, TimeUnit.SECONDS)
            .build()
        return try {
            val primary = measureLiveSocksEgress(client, SettingsManager.getDelayTestUrl())
            if (primary >= 0) primary
            else measureLiveSocksEgress(client, SettingsManager.getDelayTestUrl(true))
        } finally {
            client.connectionPool.evictAll()
            client.dispatcher.executorService.shutdown()
        }
    }

    private fun measureLiveSocksEgress(client: OkHttpClient, url: String): Long = runCatching {
        val started = System.nanoTime()
        client.newCall(Request.Builder().url(url).build()).execute().use { response ->
            if (response.code in 200..399) {
                ((System.nanoTime() - started) / 1_000_000).coerceAtLeast(1)
            } else {
                -1L
            }
        }
    }.getOrDefault(-1L)

    /**
     * Stops the V2Ray core service.
     * Unregisters broadcast receivers, stops notifications, and shuts down plugins.
     * @return True if the core was stopped successfully, false otherwise.
     */
    fun stopCoreLoop(): Boolean {
        cancelPendingStart()
        acceptedRoute = null
        ConnectionRouteState.clearLive()
        val service = getService() ?: return false
        acceptedRouteFile(service).delete()
        RuntimeJournal.record(service, "stopping")

        networkMonitor?.unregister()
        networkMonitor = null
        currentVpnInterface = null

        // Serialize close with listener creation so an old asynchronous stop cannot kill a new route.
        synchronized(coreMutationLock) {
            runCatching { if (isRunning()) coreController.stopLoop() }
                .onFailure { LogUtil.e(AppConfig.TAG, "Core stop failed", it) }
            Zapret2RuntimeManager.stop(service)
            SlipNetRuntimeManager.stop()
            currentConfig = null
        }

        CoreNativeManager.reconcileBrowserDialer("")
        if (browserDialer != null) {
            browserDialer!!.stop()
            browserDialer = null
        }

        MessageHelper.sendMsg2UI(service, AppConfig.MSG_STATE_STOP_SUCCESS, "")
        NotificationManager.cancelNotification()

        try {
            service.unregisterReceiver(mMsgReceive)
        } catch (e: Exception) {
            LogUtil.e(AppConfig.TAG, "StartCore-Manager: Failed to unregister receiver", e)
        }

        return true
    }

    /**
     * Subscribes to upstream network changes for whichever run mode is active.
     * All three services share this manager, so the tunnel recovers from a handover in proxy only
     * and root mode as well, not just behind the VPN interface.
     */
    private fun startNetworkMonitor(service: Service) {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.P) return
        if (networkMonitor != null) return

        val connectivity = service.getSystemService(Context.CONNECTIVITY_SERVICE) as? ConnectivityManager ?: return
        networkMonitor = NetworkMonitor(
            connectivity = connectivity,
            onUnderlyingNetworksChanged = { networks -> serviceControl?.get()?.setUnderlyingNetworks(networks) },
            onHandover = { reloadCore() },
        ).also { it.register() }
    }

    /**
     * Restarts the core in place after the upstream network changed: the service, the notification
     * and the VPN interface all stay up, so nothing of this is visible.
     *
     * The config is rebuilt on purpose, outbound server domains are resolved while building it and
     * an address resolved on a network that is gone can be unusable on the new one.
     *
     * @return True if the core is running again.
     */
    @Synchronized
    private fun reloadCore(): Boolean {
        if (isReloading || stopping) return false
        val service = getService() ?: return false
        if (!isRunning()) return false
        val previous = acceptedRoute
        RuntimeJournal.record(service, "switching", previous?.route?.nodeId.orEmpty(), previous?.route?.strategyId.orEmpty())
        val expectedSelection = MmkvManager.getSelectServer()
        val expectedIntent = selectionIntent(expectedSelection)
        val token = switchGuard.begin()
        val tunFd = currentVpnInterface
        isReloading = true
        connectionTestScope.coroutineContext.cancelChildren()
        return try {
            stopCandidate(service)
            launchCore(service, tunFd, isReload = true, token = token, expectedSelection = expectedSelection)
            true
        } catch (e: Exception) {
            // A newer stop/switch owns cleanup; never resurrect a route over that intent.
            if (!switchGuard.owns(token)) {
                RuntimeJournal.record(service, "superseded")
                return false
            }
            RuntimeJournal.record(service, "candidate_rejected", expectedSelection.orEmpty())
            stopCandidate(service)
            LogUtil.e(AppConfig.TAG, "Route candidate rejected; attempting previous accepted route", e)
            val restored = previous != null && switchGuard.mayRestore(token, expectedSelection, MmkvManager.getSelectServer()) &&
                expectedIntent == selectionIntent(MmkvManager.getSelectServer()) &&
                runCatching {
                    launchCore(service, tunFd, isReload = true, restore = previous, token = token, expectedSelection = expectedSelection)
                    RuntimeJournal.record(service, "rollback_accepted", previous.route.nodeId, previous.route.strategyId)
                    LogUtil.i(AppConfig.TAG, "Route rollback stage=accepted")
                    true
                }.getOrElse {
                    if (switchGuard.owns(token)) stopCandidate(service)
                    RuntimeJournal.record(service, "rollback_failed")
                    LogUtil.e(AppConfig.TAG, "Route rollback stage=failed", it)
                    false
                }
            MessageHelper.sendMsg2UI(service, AppConfig.MSG_STATE_START_FAILURE,
                if (restored) "Candidate rejected; previous route restored." else "Candidate and restoration failed.")
            restored
        } finally {
            isReloading = false
        }
    }

    private fun runtimeMode(): String = if (SettingsManager.isRootMode()) "root" else if (SettingsManager.isVpnMode()) "vpn" else "proxy"

    private fun acceptedRouteFile(service: Service) = AtomicFile(File(service.filesDir, "v2app-accepted-route.json"))

    private fun readAcceptedRoute(service: Service): AcceptedRoute? = runCatching {
        acceptedRouteFile(service).openRead().bufferedReader().use {
            JsonUtil.fromJson(it.readText(), AcceptedRoute::class.java)
        }
    }.getOrNull()

    private fun writeAcceptedRoute(service: Service, snapshot: AcceptedRoute) {
        val file = acceptedRouteFile(service)
        val output = file.startWrite()
        try {
            output.write(JsonUtil.toJson(snapshot).toByteArray())
            file.finishWrite(output)
        } catch (failure: Exception) {
            file.failWrite(output)
            throw failure
        }
    }

    private fun selectionIntent(nodeId: String?): Pair<ProfileItem, String>? {
        val id = nodeId ?: return null
        val profile = MmkvManager.decodeServerConfig(id) ?: return null
        return profile.duplicateIdentity() to ConnectionStrategyManager.getPreferredStrategyId(id, profile)
    }

    private fun stopCandidate(service: Service) = synchronized(coreMutationLock) {
        ConnectionRouteState.clearLive()
        if (service is CoreRootService) {
            // Never leave device traffic redirected to a candidate core that is about to stop.
            RootProxyManager.stop(service)
            activeRootIpv6 = null
        }
        runCatching { if (isRunning()) coreController.stopLoop() }
        browserDialer?.stop()
        browserDialer = null
        CoreNativeManager.reconcileBrowserDialer("")
        Zapret2RuntimeManager.stop(service)
        SlipNetRuntimeManager.stop()
        currentConfig = null
    }

    /**
     * Queries and resets all outbound traffic counters in one core call.
     * Go side format: tag,direction,value;tag,direction,value;
     */
    fun queryAllOutboundTrafficStats(): List<OutboundTrafficStat> {
        // The stats manager is gone once the core stops, querying it then reaches into freed state.
        if (!isRunning()) return emptyList()

        val payload = coreController.queryAllOutboundTrafficStats()

        val result = ArrayList<OutboundTrafficStat>()

        payload.split(';').forEach { entry ->
            if (entry.isBlank()) return@forEach

            val parts = entry.split(',', limit = 3)
            if (parts.size != 3) return@forEach

            val value = parts[2].toLongOrNull() ?: return@forEach

            result.add(
                OutboundTrafficStat(
                    tag = parts[0],
                    direction = parts[1],
                    value = value,
                )
            )
        }
//        LogUtil.d(AppConfig.TAG, "Queried outbound traffic stats: $result")
        return result
    }

    /**
     * Measures the connection delay for the current V2Ray configuration.
     * Tests with primary URL first, then falls back to alternative URL if needed.
     * Also fetches remote IP information if the delay test was successful.
     */
    private fun measureV2rayDelay(requestId: String) {
        val service = getService() ?: return
        if (!isRunning() || isReloading) {
            MessageHelper.sendMsg2UI(service, AppConfig.MSG_MEASURE_DELAY_CANCEL, "", requestId)
            return
        }

        connectionTestScope.coroutineContext.cancelChildren()
        connectionTestScope.launch {
            var time = -1L
            var errorStr = ""

            try {
                time = coreController.measureDelay(SettingsManager.getDelayTestUrl())
            } catch (e: Exception) {
                LogUtil.e(AppConfig.TAG, "StartCore-Manager: Failed to measure delay", e)
                errorStr = e.message?.substringAfter("\":").orEmpty()
            }
            if (time == -1L) {
                ensureActive()
                try {
                    time = coreController.measureDelay(SettingsManager.getDelayTestUrl(true))
                } catch (e: Exception) {
                    LogUtil.e(AppConfig.TAG, "StartCore-Manager: Failed to measure delay", e)
                    errorStr = e.message?.substringAfter("\":").orEmpty()
                }
            }

            ensureActive()
            val endpoint = if (time >= 0) SpeedtestManager.getRemoteIPInfo() else null
            val result = ConnectionTestResult(
                delayMillis = time,
                errorMessage = errorStr,
                country = endpoint?.country,
                ipAddress = endpoint?.ipAddress,
            )
            withContext(Dispatchers.Main.immediate) {
                if (isRunning()) {
                    MessageHelper.sendMsg2UI(service, AppConfig.MSG_MEASURE_DELAY_RESULT, result, requestId)
                } else {
                    MessageHelper.sendMsg2UI(service, AppConfig.MSG_MEASURE_DELAY_CANCEL, "", requestId)
                }
            }
        }.invokeOnCompletion { cause ->
            if (cause is CancellationException) {
                MessageHelper.sendMsg2UI(service, AppConfig.MSG_MEASURE_DELAY_CANCEL, "", requestId)
            }
        }
    }

    /**
     * Gets the current service instance.
     * @return The current service instance, or null if not available.
     */
    private fun getService(): Service? {
        return serviceControl?.get()?.getService()
    }

    /**
     * Core callback handler implementation for handling V2Ray core events.
     * Handles startup, shutdown, socket protection, and status emission.
     */
    private class CoreCallback : CoreCallbackHandler {
        /**
         * Called when V2Ray core starts up.
         * @return 0 for success, any other value for failure.
         */
        override fun startup(): Long {
            LogUtil.i(AppConfig.TAG, "StartCore-Manager: CoreCallback startup")
            return 0
        }

        /**
         * Called when V2Ray core shuts down.
         * @return 0 for success, any other value for failure.
         */
        override fun shutdown(): Long {
            LogUtil.i(AppConfig.TAG, "StartCore-Manager: CoreCallback shutdown")
            return 0
        }

        /**
         * Called when V2Ray core emits status information.
         * @param l Status code.
         * @param s Status message.
         * @return Always returns 0.
         */
        override fun onEmitStatus(l: Long, s: String?): Long {
            LogUtil.i(AppConfig.TAG, "StartCore-Manager: CoreCallback onEmitStatus $s")
            return 0
        }
    }

    /**
     * Process finder implementation for Xray core.
     * Uses ConnectivityManager to find the owning UID of a connection based on network parameters.
     */
    private class XrayProcessFinder(context: Context) : ProcessFinder {
        private val cm: ConnectivityManager? = context.getSystemService(ConnectivityManager::class.java)

        override fun findProcessByConnection(network: String, srcIP: String, srcPort: Long, destIP: String, destPort: Long): Long {
            if (Build.VERSION.SDK_INT < Build.VERSION_CODES.Q) return -1L
            if (cm == null) return -1L
            val proto = when (network) {
                "tcp" -> OsConstants.IPPROTO_TCP
                "udp" -> OsConstants.IPPROTO_UDP
                else -> return -1L
            }

            if (destIP.isBlank() || destPort == 0L) {
                LogUtil.d(AppConfig.TAG, "ProcessFinder: Find $network connection from $srcIP:$srcPort to :$destPort, (no dest)")
                return -1L
            }

            return try {
                val uid = cm.getConnectionOwnerUid(
                    proto,
                    InetSocketAddress(srcIP, srcPort.toInt()),
                    InetSocketAddress(destIP, destPort.toInt())
                ).toLong()
                LogUtil.d(AppConfig.TAG, "ProcessFinder: Find $network connection from $srcIP:$srcPort to $destIP:$destPort, uid=$uid")
                //LogUtil.d(AppConfig.TAG, "ProcessFinder: Find $network connection from $srcIP:$srcPort to $destIP:$destPort, uid=$uid,${PackageUidResolver.uidToPackageName(uid.toString())}")

                uid
            } catch (_: Exception) {
                -1L
            }
        }
    }

    /**
     * Broadcast receiver for handling messages sent to the service.
     * Handles registration, service control, and screen events.
     */
    private class ReceiveMessageHandler : BroadcastReceiver() {
        /**
         * Handles received broadcast messages.
         * Processes service control messages and screen state changes.
         * @param ctx The context in which the receiver is running.
         * @param intent The intent being received.
         */
        override fun onReceive(ctx: Context?, intent: Intent?) {
            val serviceControl = serviceControl?.get() ?: return
            when (intent?.getIntExtra("key", 0)) {
                AppConfig.MSG_REGISTER_CLIENT -> {
                    if (isRunning()) {
                        MessageHelper.sendMsg2UI(serviceControl.getService(), AppConfig.MSG_STATE_RUNNING, "")
                    } else {
                        MessageHelper.sendMsg2UI(serviceControl.getService(), AppConfig.MSG_STATE_NOT_RUNNING, "")
                    }
                }

                AppConfig.MSG_UNREGISTER_CLIENT -> {
                    // nothing to do
                }

                AppConfig.MSG_STATE_START -> {
                    // nothing to do
                }

                AppConfig.MSG_STATE_STOP -> {
                    LogUtil.i(AppConfig.TAG, "StartCore-Manager: Stop service")
                    serviceControl.stopService()
                }

                AppConfig.MSG_STATE_RESTART -> {
                    LogUtil.i(AppConfig.TAG, "StartCore-Manager: Restart service")
                    // The UI and daemon run in separate processes, so acknowledge the active
                    // daemon before stopping it instead of relying on possibly stale UI state.
                    if (isOrderedBroadcast) resultCode = Activity.RESULT_OK

                    val pendingResult = goAsync()
                    operationScope.launch {
                        try {
                            reloadCore()
                        } finally {
                            pendingResult.finish()
                        }
                    }
                }

                AppConfig.MSG_MEASURE_DELAY -> {
                    if (isOrderedBroadcast) resultCode = Activity.RESULT_OK
                    measureV2rayDelay(intent.getStringExtra("content").orEmpty())
                }
            }

            when (intent?.action) {
                Intent.ACTION_SCREEN_OFF -> {
                    LogUtil.i(AppConfig.TAG, "StartCore-Manager: Screen off")
                    NotificationManager.stopSpeedNotification()
                }

                Intent.ACTION_SCREEN_ON -> {
                    LogUtil.i(AppConfig.TAG, "StartCore-Manager: Screen on")
                    NotificationManager.startSpeedNotification()
                }
            }
        }
    }
}
