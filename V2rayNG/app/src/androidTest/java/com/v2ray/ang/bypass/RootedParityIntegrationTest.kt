package com.v2ray.ang.bypass

import android.content.BroadcastReceiver
import android.content.Intent
import android.content.IntentFilter
import androidx.core.content.ContextCompat
import com.v2ray.ang.helper.MessageHelper
import com.v2ray.ang.util.Utils
import java.util.concurrent.CountDownLatch
import java.util.concurrent.TimeUnit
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
import java.util.concurrent.Executors

/** Real app/daemon/tasks/root boundaries. Network acceptance uses an owned HTTP fixture. */
@RunWith(AndroidJUnit4::class)
class RootedParityIntegrationTest {
    private val context: Context = InstrumentationRegistry.getInstrumentation().targetContext

    @Before fun configureDeterministicRouting() {
        MmkvManager.encodeRoutingRulesets(mutableListOf(RulesetItem(id = "ci-disabled", enabled = false)))
        MmkvManager.encodeSettings(AppConfig.PREF_MODE, "PROXY")
        MmkvManager.encodeSettings(AppConfig.PREF_ROOT_MODE_ENABLE, true)
        MmkvManager.encodeSettings(AppConfig.PREF_SOCKS_PORT, AppConfig.PORT_SOCKS)
        MmkvManager.encodeSettings(AppConfig.PREF_ENABLE_LOCAL_PROXY, true)
        MmkvManager.encodeSettings(AppConfig.PREF_LOCAL_DNS_ENABLED, false)
        MmkvManager.encodeSettings(AppConfig.PREF_IPV6_ENABLED, false)
    }

    @Test fun rootedLifecycleRollbackAndCleanup() {
        assertTrue("Actual app su uid must be 0", RootManager.isRootAvailable(forceRefresh = true))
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
            } finally {
                LauncherManager.stopService(context)
                await("route cleared") { ConnectionRouteState.currentRoute() == null }
                await("TUN removed") { !root("ip link show ${AppConfig.ROOT_TUN_NAME}").success }
                assertFalse(root("iptables -t mangle -S ${AppConfig.ROOT_IPTABLES_CHAIN}").success)
                assertFalse(root("ip rule show").output.contains("lookup ${AppConfig.ROOT_ROUTE_TABLE}"))
                LauncherManager.stopService(context)
            }
        }
    }

    @Test fun customProfilesPersistAndNativeWorkersRespectOwnership() {
        assertTrue(RootManager.isRootAvailable(forceRefresh = true))
        val builtIn = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID))
        val custom = builtIn.copy(id = "custom:zapret2:ci", name = "CI custom", repeats = 2)
        assertTrue(Zapret2ProfileManager.saveCustom(custom).success)
        assertEquals(custom, Zapret2ProfileManager.find(custom.id))
        val node = ProfileItem.create(EConfigType.VLESS).apply {
            server = "127.0.0.1"; serverPort = "443"; network = "ws"; security = "tls"; password = "ci"
        }
        assertTrue(ConnectionStrategyManager.getCompatibleStrategies(node).any { it.id == custom.id })
        try {
            val start = Zapret2RuntimeManager.start(context, "ci-zapret", node, custom, ownedSourcePorts = listOf(43123), testSession = true, ownerId = "ci-zapret-owner")
            assertTrue("Native nfqws2 startup: ${start.message}", start.success)
            assertTrue(Zapret2RuntimeManager.ownsRoute("ci-zapret", custom.id))
            Zapret2RuntimeManager.stop(context, "different-owner")
            assertTrue(Zapret2RuntimeManager.ownsRoute("ci-zapret", custom.id))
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
        assertTrue(RootManager.isRootAvailable(forceRefresh = true))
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
            val uuid = "22222222-2222-2222-2222-222222222222"
            controller.startLoop("""{"log":{"loglevel":"warning"},"inbounds":[{"listen":"127.0.0.1","port":19091,"protocol":"vless","settings":{"clients":[{"id":"$uuid"}],"decryption":"none"},"streamSettings":{"network":"ws","wsSettings":{"path":"/ci","host":"front.example.com"}}}],"outbounds":[{"protocol":"freedom"}]}""", 0)
            val id = "ci-domain"
            val node = ProfileItem.create(EConfigType.VLESS).apply {
                server = "127.0.0.1"; serverPort = "19091"; password = uuid
                network = "ws"; host = "front.example.com"; path = "/ci"
            }
            MmkvManager.encodeServerConfig(id, node)
            MmkvManager.encodeSettings(AppConfig.PREF_DELAY_TEST_URL, "http://127.0.0.1:${http.port}/generate_204")
            try {
                val result = smartTest(id, ConnectionStrategyManager.currentDirectStrategyId(), DomainCandidateField.HOST.name, "front.example.com")
                assertEquals(ConnectionTestStatus.PASS, result.status)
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

    private fun root(command: String): RootShell.Result = RootShell.runScript(context, "ci-probe.sh", command)

    private fun await(label: String, timeoutMs: Long = 30_000, predicate: () -> Boolean) {
        val until = System.currentTimeMillis() + timeoutMs
        while (System.currentTimeMillis() < until) {
            if (predicate()) return
            Thread.sleep(100)
        }
        fail("Timed out waiting for $label")
    }

    private class HttpFixture : Closeable {
        private val server = ServerSocket(0)
        private val executor = Executors.newCachedThreadPool()
        val port: Int get() = server.localPort
        init {
            executor.execute {
                while (!server.isClosed) {
                    val socket = runCatching { server.accept() }.getOrNull() ?: break
                    executor.execute {
                        socket.use {
                            it.soTimeout = 5000
                            val reader = it.getInputStream().bufferedReader()
                            while (!reader.readLine().isNullOrEmpty()) { /* drain HTTP request */ }
                            it.getOutputStream().write("HTTP/1.1 204 No Content\r\nContent-Length: 0\r\nConnection: close\r\n\r\n".toByteArray())
                        }
                    }
                }
            }
        }
        override fun close() { server.close(); executor.shutdownNow() }
    }
}
