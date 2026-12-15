package com.v2ray.ang.bypass

import android.content.BroadcastReceiver
import android.content.Intent
import android.content.IntentFilter
import androidx.core.content.ContextCompat
import com.v2ray.ang.helper.MessageHelper
import com.v2ray.ang.util.Utils
import java.util.concurrent.CountDownLatch
import java.util.concurrent.TimeUnit
import java.util.concurrent.atomic.AtomicBoolean
import android.content.Context
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import com.v2ray.ang.AppConfig
import com.v2ray.ang.core.LauncherManager
import com.v2ray.ang.core.SlipNetRuntimeManager
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.root.RootManager
import com.v2ray.ang.root.RootShell
import com.v2ray.ang.root.Zapret2RuntimeManager
import com.v2ray.ang.fmt.SlipNetFmt
import kotlinx.coroutines.runBlocking
import org.junit.Assert.*
import org.junit.Test
import org.junit.Before
import org.junit.After
import java.io.File
import com.v2ray.ang.dto.TestServiceMessage
import com.v2ray.ang.dto.entities.RulesetItem
import com.v2ray.ang.core.CoreNativeManager
import com.v2ray.ang.extension.serializable
import libv2ray.CoreCallbackHandler
import java.util.UUID
import java.util.Base64
import org.junit.runner.RunWith
import java.io.Closeable
import java.net.ServerSocket
import java.net.Socket
import java.util.concurrent.Executors
import java.util.concurrent.atomic.AtomicInteger

/** Real app/daemon/tasks/root boundaries. Network acceptance uses an owned HTTP fixture. */
@RunWith(AndroidJUnit4::class)
class RootedParityIntegrationTest {
    private val context: Context = InstrumentationRegistry.getInstrumentation().targetContext

    @Before fun configureDeterministicRouting() {
        requireAppRoot()
        MmkvManager.encodeSettings(AppConfig.PREF_LOGLEVEL, "debug")
        com.v2ray.ang.util.LogUtil.refreshLogLevel()
        File(context.filesDir, "v2app-runtime-events.jsonl").delete()
        ConnectionRouteState.clearLive()
        MmkvManager.encodeRoutingRulesets(mutableListOf(RulesetItem(id = "ci-disabled", enabled = false)))
        MmkvManager.encodeSettings(AppConfig.PREF_MODE, "PROXY")
        MmkvManager.encodeSettings(AppConfig.PREF_ROOT_MODE_ENABLE, true)
        MmkvManager.encodeSettings(AppConfig.PREF_SOCKS_PORT, AppConfig.PORT_SOCKS)
        MmkvManager.encodeSettings(AppConfig.PREF_ENABLE_LOCAL_PROXY, true)
        MmkvManager.encodeSettings(AppConfig.PREF_LOCAL_DNS_ENABLED, false)
        MmkvManager.encodeSettings(AppConfig.PREF_IPV6_ENABLED, false)
    }

    @After fun retainUpgradeMarker() {
        File(context.filesDir, "ci-upgrade-marker").writeText("v2app-data-retained")
    }

    private fun journal(): String = File(context.filesDir, "v2app-runtime-events.jsonl").takeIf { it.isFile }?.readText().orEmpty()

    @Test fun domainProviderCatalogIsPinnedAndClassifiesLiteralAddresses() {
        val catalog = DomainProviderRegistry.catalog(context)
        assertEquals("v2app.domain-provider/v1", catalog.schema)
        assertEquals("286121b33d0978dbf01bb0c52c06013091c6fa9f", catalog.cidrSource.commit)
        assertEquals("ed62611d7bee44136a630e233c29e4cd07cf155c", catalog.domainSource.commit)
        assertEquals("3a06308b4c2bfda62d66b28ccdb6758a738d8457", catalog.fingerprintSource.commit)
        assertEquals(setOf("cloudflare", "akamai", "fastly"), catalog.providers.map { it.id }.toSet())
        assertEquals("cloudflare", DomainProviderRegistry.classifyHost(context, "104.16.12.34")?.id)
        assertEquals("cloudflare", DomainProviderRegistry.classifyHost(context, "2606:4700:4700::1111")?.id)

        val unknown = ProfileItem.create(EConfigType.VLESS).apply {
            server = "203.0.113.10"
            serverPort = "443"
            network = "ws"
            security = "tls"
        }
        val unknownPlan = DomainCandidateResolver.capabilityPlan(context, unknown, DomainCandidateField.SNI)
        assertEquals(null, unknownPlan.providerId)
        assertFalse(unknownPlan.automaticDiscovery)
        val unknownDiscovery = DomainCandidateResolver.discover(
            context,
            "ci-non-cdn",
            unknown,
            DomainCandidateField.SNI,
            "manual-one.example.com, manual-two.example.com",
            includeAutomatic = true,
        )
        assertEquals(0, unknownDiscovery.automaticCount)
        assertEquals(
            listOf("manual-one.example.com", "manual-two.example.com"),
            unknownDiscovery.candidates,
        )
    }

    @Test fun rootedLifecycleRollbackAndCleanup() {
        HttpFixture().use { http ->
            val good = "ci-accepted"
            val bad = "ci-rejected"
            MmkvManager.encodeSettings(AppConfig.PREF_MODE, "PROXY")
            MmkvManager.encodeSettings(AppConfig.PREF_ROOT_MODE_ENABLE, true)
            MmkvManager.encodeSettings(AppConfig.PREF_DELAY_TEST_URL, "http://127.0.0.1:${http.port}/generate_204")
            MmkvManager.encodeSettings(AppConfig.PREF_ENABLE_LOCAL_PROXY, true)
            MmkvManager.encodeSettings(AppConfig.PREF_IPV6_ENABLED, false)
            MmkvManager.encodeServerConfig(good, ProfileItem.create(EConfigType.CUSTOM).apply { remarks = "CI accepted" })
            MmkvManager.encodeServerRaw(good, """{"log":{"loglevel":"warning"},"inbounds":[{"tag":"socks","listen":"127.0.0.1","port":10809,"protocol":"socks","settings":{"auth":"noauth","udp":true}}],"outbounds":[{"tag":"proxy","protocol":"freedom"}]}""")
            MmkvManager.encodeServerConfig(bad, ProfileItem.create(EConfigType.CUSTOM).apply { remarks = "CI rejected" })
            MmkvManager.encodeServerRaw(bad, """{"outbounds":[{"protocol":"not-a-protocol"}]}""")
            try {
                LauncherManager.startService(context, good)
                await("accepted route") { ConnectionRouteState.currentRoute()?.nodeId == good }
                await("root TUN installed") { root("ip link show ${AppConfig.ROOT_TUN_NAME}").success }
                LauncherManager.startService(context, good) // equivalent start must retain one owner
                assertEquals(good, ConnectionRouteState.currentRoute()?.nodeId)
                assertTrue(root("iptables -t mangle -S ${AppConfig.ROOT_IPTABLES_CHAIN}").success)

                // Changing the actual Normal IPv6 condition must recreate root capture.
                val acceptedProfile = requireNotNull(MmkvManager.decodeServerConfig(good))
                assertTrue(ConnectionStrategyManager.setPreferredStrategyId(good, acceptedProfile, ConnectionStrategyManager.DIRECT_IPV6_NORMAL_ID))
                LauncherManager.restartService(context)
                await("IPv6 Normal condition accepted") {
                    ConnectionRouteState.currentRoute()?.strategyId == ConnectionStrategyManager.DIRECT_IPV6_NORMAL_ID
                }
                val rootConfig = File(context.filesDir, "${AppConfig.ROOT_RUNTIME_DIR}/tun2socks.yml")
                assertTrue("IPv6 condition rendered into owned root helper", rootConfig.readText().contains("  ipv6:"))
                assertTrue(ConnectionStrategyManager.setPreferredStrategyId(good, acceptedProfile, ConnectionStrategyManager.DIRECT_IPV4_NORMAL_ID))
                LauncherManager.restartService(context)
                await("IPv4 Normal condition restored") {
                    ConnectionRouteState.currentRoute()?.strategyId == ConnectionStrategyManager.DIRECT_IPV4_NORMAL_ID
                }
                assertFalse("IPv4 condition removes IPv6 helper configuration", rootConfig.readText().contains("  ipv6:"))

                assertTrue(root("iptables -t mangle -N V2APP_CI_EXTERNAL; iptables -t mangle -A V2APP_CI_EXTERNAL -j RETURN").success)
                val before = requireNotNull(ConnectionRouteState.currentRoute())
                val rejected = CountDownLatch(1)
                val receiver = object : BroadcastReceiver() {
                    override fun onReceive(context: Context?, intent: Intent?) {
                        if (intent?.getIntExtra("key", 0) == AppConfig.MSG_STATE_START_FAILURE) rejected.countDown()
                    }
                }
                ContextCompat.registerReceiver(context, receiver, IntentFilter(AppConfig.BROADCAST_ACTION_ACTIVITY), Utils.receiverFlags())
                try {
                    MmkvManager.setSelectServer(bad)
                    LauncherManager.restartService(context)
                    assertTrue("candidate rejection acknowledged", rejected.await(30, TimeUnit.SECONDS))
                    await("previous accepted route restored") { ConnectionRouteState.currentRoute() == before }
                } finally { context.unregisterReceiver(receiver) }
                assertEquals("selection must remain distinct from restored live route", bad, MmkvManager.getSelectServer())
                assertTrue(root("ip link show ${AppConfig.ROOT_TUN_NAME}").success)

                // Smart Test is isolated and must not replace the live route.
                val result = smartTest(bad, ConnectionStrategyManager.currentDirectStrategyId())
                assertEquals(ConnectionTestStatus.FAIL, result.status)
                assertEquals(before, ConnectionRouteState.currentRoute())

                MmkvManager.setSelectServer(good)
                LauncherManager.restartService(context)
                await("accepted restart") { ConnectionRouteState.currentRoute()?.nodeId == good }
                val handoversBefore = journal().split("switching").size
                assertTrue(root("svc wifi disable; sleep 2; svc wifi enable").success)
                await("network handover reload", 45_000) { journal().split("switching").size > handoversBefore }
                await("route after handover") { ConnectionRouteState.currentRoute()?.nodeId == good }

                // A crash during a switch must retain the previous accepted runtime identity.
                MmkvManager.setSelectServer(bad)
                val daemonPid = root("pidof ${context.packageName}:daemon").output.trim().toInt()
                assertTrue(root("kill -9 $daemonPid").success)
                await("durable crash rollback", 45_000) { journal().contains("crash_rollback_accepted") }
                await("root recovery after daemon death") { root("ip link show ${AppConfig.ROOT_TUN_NAME}").success }
                assertEquals(before, ConnectionRouteState.currentRoute())
                assertTrue(root("iptables -t mangle -S V2APP_CI_EXTERNAL").success)

                // Stop wins while a candidate is waiting for egress; no stale rollback.
                val slow = "ci-inflight"
                MmkvManager.encodeServerConfig(slow, ProfileItem.create(EConfigType.CUSTOM))
                MmkvManager.encodeServerRaw(slow, requireNotNull(MmkvManager.decodeServerRaw(good)))
                http.holdResponses()
                MmkvManager.setSelectServer(slow)
                LauncherManager.restartService(context)
                assertTrue("candidate reached owned HTTP response barrier", http.blocked.await(10, TimeUnit.SECONDS))
                assertTrue(
                    "root TUN must exist before final egress acceptance can complete",
                    root("ip link show ${AppConfig.ROOT_TUN_NAME}").success,
                )
                assertTrue(
                    "owned root rules must exist before final egress acceptance can complete",
                    root("iptables -t mangle -S ${AppConfig.ROOT_IPTABLES_CHAIN}").success,
                )
                await("candidate in flight") { ConnectionRouteState.currentRoute() == null }
                LauncherManager.stopService(context)
                await("cancelled route TUN cleanup") { !root("ip link show ${AppConfig.ROOT_TUN_NAME}").success }
                http.releaseResponses()
                await("cancelled candidate relinquished ownership", 45_000) { journal().contains("superseded") }
                assertNull(ConnectionRouteState.currentRoute())
                assertTrue(root("iptables -t mangle -S V2APP_CI_EXTERNAL").success)
                assertFalse(File(context.filesDir, "v2app-accepted-route.json").exists())
            } finally {
                LauncherManager.stopService(context)
                await("route cleared") { ConnectionRouteState.currentRoute() == null }
                await("TUN removed") { !root("ip link show ${AppConfig.ROOT_TUN_NAME}").success }
                assertFalse(root("iptables -t mangle -S ${AppConfig.ROOT_IPTABLES_CHAIN}").success)
                assertFalse(root("ip rule show").output.contains("lookup ${AppConfig.ROOT_ROUTE_TABLE}"))
                LauncherManager.stopService(context)
                root("svc wifi enable; iptables -t mangle -F V2APP_CI_EXTERNAL; iptables -t mangle -X V2APP_CI_EXTERNAL")
            }
        }
    }

    @Test fun sharedProxyAndVpnSwitchStopContracts() {
        HttpFixture().use { http ->
            val good = "ci-shared-good"
            val bad = "ci-shared-bad"
            MmkvManager.encodeServerConfig(good, ProfileItem.create(EConfigType.CUSTOM))
            MmkvManager.encodeServerConfig(bad, ProfileItem.create(EConfigType.CUSTOM))
            MmkvManager.encodeServerRaw(good, """{"inbounds":[{"listen":"127.0.0.1","port":10809,"protocol":"socks","settings":{"auth":"noauth","udp":true}}],"outbounds":[{"tag":"proxy","protocol":"freedom"}]}""")
            MmkvManager.encodeServerRaw(bad, """{"outbounds":[{"protocol":"not-a-protocol"}]}""")
            MmkvManager.encodeSettings(AppConfig.PREF_DELAY_TEST_URL, "http://127.0.0.1:${http.port}/generate_204")
            MmkvManager.encodeSettings(AppConfig.PREF_ROOT_MODE_ENABLE, false)
            MmkvManager.encodeSettings(AppConfig.PREF_USE_HEV_TUNNEL, true)
            assertTrue(root("appops set ${context.packageName} ACTIVATE_VPN allow").success)
            for (mode in listOf("PROXY", AppConfig.VPN)) {
                MmkvManager.encodeSettings(AppConfig.PREF_MODE, mode)
                try {
                    LauncherManager.startService(context, good)
                    await("$mode cold accepted") { ConnectionRouteState.currentRoute()?.nodeId == good }
                    val original = ConnectionRouteState.currentRoute()
                    LauncherManager.startService(context, good)
                    // Acknowledged in-place restart also proves equivalent start did not replace/stop its owner.
                    val switches = journal().split("switching").size
                    val rollbacks = journal().split("rollback_accepted").size
                    MmkvManager.setSelectServer(bad)
                    LauncherManager.restartService(context)
                    await("$mode switch handled") { journal().split("switching").size > switches }
                    await("$mode previous route restored") { ConnectionRouteState.currentRoute() == original && journal().split("rollback_accepted").size > rollbacks }
                    assertEquals(bad, MmkvManager.getSelectServer())
                } finally {
                    LauncherManager.stopService(context)
                    await("$mode stop") { ConnectionRouteState.currentRoute() == null }
                    await("$mode core listener closed") {
                        runCatching { java.net.Socket().use { it.connect(java.net.InetSocketAddress("127.0.0.1", 10809), 100); false } }.getOrDefault(true)
                    }
                    LauncherManager.stopService(context)
                }
            }
        }
    }

    @Test fun customProfilesPersistAndNativeWorkersRespectOwnership() {
        val builtIn = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID))
        val custom = builtIn.copy(id = "custom:zapret2:ci", name = "CI custom", repeats = 2)
        assertTrue(Zapret2ProfileManager.saveCustom(custom).success)
        assertEquals(custom, Zapret2ProfileManager.find(custom.id))
        val node = ProfileItem.create(EConfigType.VLESS).apply {
            server = "127.0.0.1"; serverPort = "443"; network = "ws"; security = "tls"; password = "ci"
        }
        assertTrue(ConnectionStrategyManager.getCompatibleStrategies(node).any { it.id == custom.id })
        try {
            val died = CountDownLatch(1)
            val start = Zapret2RuntimeManager.start(context, "ci-zapret", node, custom, ownedSourcePorts = listOf(43123), testSession = true, ownerId = "ci-zapret-owner", onUnexpectedExit = { died.countDown() })
            assertTrue("Native nfqws2 startup: ${start.message}", start.success)
            assertTrue(Zapret2RuntimeManager.ownsRoute("ci-zapret", custom.id))
            Zapret2RuntimeManager.stop(context, "different-owner")
            assertTrue(Zapret2RuntimeManager.ownsRoute("ci-zapret", custom.id))
            assertTrue(root("pidof libzapret2_nfqws.so | xargs kill -9").success)
            assertTrue("worker death callback", died.await(10, TimeUnit.SECONDS))
            assertFalse(Zapret2RuntimeManager.ownsRoute("ci-zapret", custom.id))
        } finally {
            Zapret2RuntimeManager.stop(context, "ci-zapret-owner")
            assertFalse(Zapret2RuntimeManager.ownsRoute("ci-zapret", custom.id))
            assertTrue(Zapret2ProfileManager.deleteCustom(custom.id))
            assertNull(Zapret2ProfileManager.find(custom.id))
        }
        val opaque = "slipnet-enc://invalid-ci-fixture"
        val profile = requireNotNull(SlipNetFmt.parse(opaque))
        assertEquals(opaque, profile.server)
        assertEquals("SlipNet", ProfilePresentation.name(profile))
        val start = SlipNetRuntimeManager.start(context, profile)
        assertFalse("Invalid URI must never become ready", start.success)
        SlipNetRuntimeManager.stop()
        assertFalse(SlipNetRuntimeManager.isBridgeReady())
    }

    @Test fun slipnetRealReadinessTasksAndWorkerDeath() {
        val fields = mutableListOf("18", "ssh", "CI SlipNet", "127.0.0.1", "", "0", "30", "bbr", "10880", "127.0.0.1", "0", "",
            "", "", "1", "v2app-ci", "ci-transport-only", "22222", "", "127.0.0.1")
        val raw = "slipnet://" + Base64.getEncoder().encodeToString(fields.joinToString("|").toByteArray())
        val profile = requireNotNull(SlipNetFmt.parse(raw))
        val id = "ci-slipnet"
        MmkvManager.encodeServerConfig(id, profile)
        MmkvManager.encodeSettings(AppConfig.PREF_DELAY_TEST_URL, "https://www.google.com/generate_204")
        try {
            LauncherManager.startService(context, id)
            await("SlipNet accepted live route", 45_000) { ConnectionRouteState.currentRoute()?.let { it.nodeId == id && it.requiresSlipNet } == true }
            assertTrue(SlipNetRuntimeManager.isBridgeReady())
            val result = smartTest(id, ConnectionStrategyManager.SLIPNET_NATIVE_ID)
            assertEquals(ConnectionTestStatus.PASS, result.status)
            assertEquals(id, ConnectionRouteState.currentRoute()?.nodeId)
            // Exactly the packaged CLI process is killed, not the app or arbitrary root state.
            assertTrue(root("pidof libslipnet_exec.so | xargs kill -9").success)
            await("worker exit invalidates live route") { ConnectionRouteState.currentRoute() == null }
            await("worker death removes TUN") { !root("ip link show ${AppConfig.ROOT_TUN_NAME}").success }
            assertFalse(SlipNetRuntimeManager.isBridgeReady())
            val scanned = SlipNetRuntimeManager.scanResolver(context, profile, "127.0.0.1", timeoutMs = 1000)
            assertFalse(scanned.output.contains(raw))

            // No --ip/--ips override: the pinned CLI must enter its own embedded resolver-list path.
            // Cancel as soon as that path is observed so CI proves the native behavior without doing a broad scan.
            val builtInListSeen = AtomicBoolean(false)
            val defaultScan = SlipNetRuntimeManager.scan(
                context = context,
                profile = profile,
                options = SlipNetRuntimeManager.ScanOptions(timeoutMs = 100, concurrency = 1),
                onOutput = { line ->
                    if (line.contains("built-in resolver list", ignoreCase = true)) {
                        builtInListSeen.set(true)
                        SlipNetRuntimeManager.cancelScan()
                    }
                },
            )
            assertTrue("Pinned SlipNet CLI must use its embedded default resolver list", builtInListSeen.get())
            assertFalse(defaultScan.output.contains(raw))
        } finally {
            LauncherManager.stopService(context)
            await("SlipNet root cleanup") { !root("ip link show ${AppConfig.ROOT_TUN_NAME}").success }
        }
    }

    @Test fun domainCandidateAcceptanceApplyAndStaleResultRejection() {
        CoreNativeManager.initCoreEnv(context)
        val controller = CoreNativeManager.newCoreController(object : CoreCallbackHandler {
            override fun startup(): Long = 0
            override fun shutdown(): Long = 0
            override fun onEmitStatus(code: Long, status: String?): Long = 0
        })
        HttpFixture().use { http ->
            http.assertHealthy()
            MmkvManager.encodeSettings(AppConfig.PREF_LOGLEVEL, "debug")
            val uuid = "22222222-2222-2222-2222-222222222222"
            // Pinned Xray blocks private VLESS targets by default. Allow only this owned fixture.
            controller.startLoop("""{"log":{"loglevel":"debug"},"inbounds":[{"listen":"127.0.0.1","port":19091,"protocol":"vless","settings":{"clients":[{"id":"$uuid"}],"decryption":"none"},"streamSettings":{"network":"ws","wsSettings":{"path":"/ci","host":"front.example.com"}}}],"outbounds":[{"protocol":"freedom","settings":{"finalRules":[{"action":"allow","ip":["127.0.0.1/32"],"port":"${http.port}"}]}}]}""", 0)
            val id = "ci-domain"
            val node = ProfileItem.create(EConfigType.VLESS).apply {
                server = "127.0.0.1"; serverPort = "19091"; password = uuid
                method = "none"; network = "ws"; host = "front.example.com"; path = "/ci"
            }
            MmkvManager.encodeServerConfig(id, node)
            MmkvManager.encodeSettings(AppConfig.PREF_DELAY_TEST_URL, "http://127.0.0.1:${http.port}/generate_204")
            try {
                val result = smartTest(id, ConnectionStrategyManager.currentDirectStrategyId(), DomainCandidateField.HOST.name, "front.example.com")
                assertEquals("Domain probe ${result.stage}: ${result.evidence} ${result.reason}; HTTP accepted=${http.accepted.get()} completed=${http.completed.get()}", ConnectionTestStatus.PASS, result.status)
                assertTrue(DomainCandidateResolver.apply(id, DomainCandidateField.HOST, "front.example.com"))
                assertEquals("front.example.com", MmkvManager.decodeServerConfig(id)?.host)
                MmkvManager.encodeServerConfig(id, node.copy(path = "/new-user-edit"))
                assertFalse(DomainCandidateResolver.apply(id, DomainCandidateField.HOST, "front.example.com"))
                assertNull(ConnectionRouteState.currentRoute())
            } finally { controller.stopLoop() }
        }
    }

    private fun smartTest(nodeId: String, strategyId: String, field: String = "", candidate: String = ""): ConnectionLabResult {
        val requestId = UUID.randomUUID().toString()
        val done = CountDownLatch(1)
        var result: ConnectionLabResult? = null
        val receiver = object : BroadcastReceiver() {
            override fun onReceive(context: Context?, intent: Intent?) {
                if (intent == null || intent.getStringExtra(MessageHelper.EXTRA_REQUEST_ID) != requestId) return
                if (intent.getIntExtra("key", 0) != AppConfig.MSG_CONNECTION_LAB_RESULT) return
                result = intent.serializable("content")
                done.countDown()
            }
        }
        ContextCompat.registerReceiver(context, receiver, IntentFilter(AppConfig.BROADCAST_ACTION_ACTIVITY), Utils.receiverFlags())
        try {
            MessageHelper.sendMsg2TestService(context, TestServiceMessage(AppConfig.MSG_CONNECTION_LAB_START,
                serverGuids = listOf(nodeId), strategyId = strategyId, domainField = field, domainCandidate = candidate), requestId)
            assertTrue("tasks process result", done.await(45, TimeUnit.SECONDS))
            return requireNotNull(result)
        } finally { context.unregisterReceiver(receiver) }
    }

    private fun requireAppRoot() {
        if (RootManager.isRootAvailable(forceRefresh = true)) return
        val pid = android.os.Process.myPid()
        val command = "/system/bin/sh -c 'ls -ldZ /system/xbin /system/xbin/su; getenforce; cat /proc/$pid/status'"
        val shell = InstrumentationRegistry.getInstrumentation().uiAutomation.executeShellCommand(command).use {
            android.os.ParcelFileDescriptor.AutoCloseInputStream(it).bufferedReader().readText()
        }
        if (RootManager.isRootAvailable(forceRefresh = true)) return
        val appPath = System.getenv("PATH").orEmpty()
        val candidates = (appPath.split(':').map { File(it, "su") } + File("/system/xbin/su")).distinct()
            .joinToString { file -> runCatching {
                val stat = android.system.Os.stat(file.path)
                "${file.path}: executable=${file.canExecute()} mode=${Integer.toOctalString(stat.st_mode)} inode=${stat.st_ino}"
            }.getOrElse { "${file.path}: $it" } }
        val status = File("/proc/self/status").readLines().filter { it.startsWith("NoNewPrivs:") || it.startsWith("Uid:") }
        fail("Actual app su uid must be 0; PATH=$appPath; $candidates; $status; shell=$shell; mount=${android.system.Os.readlink("/proc/self/ns/mnt")}")
    }

    private fun root(command: String): RootShell.Result = RootShell.runScript(context, "ci-probe.sh", command)

    private fun await(label: String, timeoutMs: Long = 30_000, predicate: () -> Boolean) {
        val until = System.currentTimeMillis() + timeoutMs
        while (System.currentTimeMillis() < until) {
            if (predicate()) return
            Thread.sleep(100)
        }
        fail("Timed out waiting for $label; journal=${journal().takeLast(3000)}")
    }

    @Test fun zapretStartupFailureStopsItsWorkerAndReportsStage() {
        val uid = context.applicationInfo.uid
        val runtime = "/data/local/tmp/v2app-zapret-start-failure-$uid"
        val lib = File(context.filesDir, "ci-failure-zapret-lib.lua")
        val anti = File(context.filesDir, "ci-failure-zapret-antidpi.lua")
        context.assets.open("zapret2/zapret-lib.lua").use { input -> lib.outputStream().use { input.copyTo(it) } }
        context.assets.open("zapret2/zapret-antidpi.lua").use { input -> anti.outputStream().use { input.copyTo(it) } }
        val binary = File(context.applicationInfo.nativeLibraryDir, "libzapret2_nfqws.so").absolutePath
        val strategy = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID))
        val script = Zapret2RuntimeManager.buildStartScript(binary, lib.absolutePath, anti.absolutePath,
            runtime, "$runtime/zapret-lib.lua", "$runtime/zapret-antidpi.lua", "$runtime/pid", "$runtime/log",
            "$runtime/exit", listOf("127.0.0.1"), 443, strategy.l7,
            Zapret2ProfileManager.buildStrategyArguments(strategy), listOf(19981))
        try {
            // Fail the actual rule installation after the real native NFQUEUE worker starts.
            val result = RootShell.runScript(context, "ci-zapret-start-failure.sh", "iptables() { return 77; }\n" + script)
            assertFalse("Injected installation failure is preserved", result.success)
            assertTrue(result.output, result.output.contains("stage=iptables-v4"))
            val pid = Regex("V2APP_ZAPRET_ERROR[^\\n]*pid=(\\d+)").find(result.output)?.groupValues?.get(1)
            assertNotNull("Failure identifies its worker", pid)
            assertFalse("Failed setup must not leave the native worker alive", root("kill -0 $pid 2>/dev/null").success)
            assertFalse("Failed setup must not leave packet rules", root("iptables -t mangle -S V2APP_ZAPRET2 2>/dev/null").success)
        } finally {
            lib.delete(); anti.delete()
            root("rm -rf '$runtime'")
        }
    }

    internal class HttpFixture : Closeable {
        private val server = ServerSocket(0)
        private val executor = Executors.newCachedThreadPool()
        val port: Int get() = server.localPort
        val accepted = AtomicInteger()
        val completed = AtomicInteger()
        val blocked = CountDownLatch(1)
        @Volatile private var responseBarrier: CountDownLatch? = null
        fun holdResponses() { responseBarrier = CountDownLatch(1) }
        fun releaseResponses() { responseBarrier?.countDown(); responseBarrier = null }
        fun assertHealthy() {
            Socket("127.0.0.1", port).use { socket ->
                socket.soTimeout = 2000
                socket.getOutputStream().write("GET /generate_204 HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n".toByteArray())
                assertEquals("HTTP fixture", "HTTP/1.1 204 No Content", socket.getInputStream().bufferedReader().readLine())
            }
        }
        init {
            executor.execute {
                while (!server.isClosed) {
                    val socket = runCatching { server.accept() }.getOrNull() ?: break
                    accepted.incrementAndGet()
                    executor.execute {
                        socket.use {
                            it.soTimeout = 5000
                            val reader = it.getInputStream().bufferedReader()
                            while (!reader.readLine().isNullOrEmpty()) { /* drain HTTP request */ }
                            responseBarrier?.let { barrier ->
                                blocked.countDown()
                                check(barrier.await(45, TimeUnit.SECONDS)) { "HTTP response barrier expired" }
                            }
                            it.getOutputStream().write("HTTP/1.1 204 No Content\r\nContent-Length: 0\r\nConnection: close\r\n\r\n".toByteArray())
                            completed.incrementAndGet()
                        }
                    }
                }
            }
        }
        override fun close() { releaseResponses(); server.close(); executor.shutdownNow() }
    }
}
