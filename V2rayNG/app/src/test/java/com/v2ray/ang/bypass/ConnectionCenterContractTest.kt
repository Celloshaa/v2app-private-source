package com.v2ray.ang.bypass

import com.google.gson.JsonParser
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.ui.bypass.*
import com.v2ray.ang.ui.main.*
import org.junit.jupiter.api.Assertions.*
import org.junit.jupiter.api.Test

class ConnectionCenterContractTest {
    @Test fun routeSwitchRefreshesLiveLabelWithoutReplacingTheSelectedPreference() {
        val old = RuntimeRoute("node", "old", false, true)
        val next = old.copy(strategyId = "new")
        val initial = MainUiState(isRunning = true, activeRoute = old, selectedGuid = "node",
            status = MainStatus.Connected)
        val switched = initial.observeConditions(next, "preferred-node", false, false)
        assertEquals(next, switched.activeRoute)
        assertEquals("preferred-node", switched.selectedGuid)
        assertEquals(MainStatus.Connected, switched.status)
        val stopped = switched.copy(isRunning = false).observeConditions(next, null, false, false)
        assertNull(stopped.activeRoute)
        assertEquals(MainStatus.Disconnected, stopped.status)
    }

    @Test fun routePollingPreservesNormalTestProgressAndHandlesTestCompletion() {
        val route = RuntimeRoute("node", "strategy", false, true)
        val progress = MainStatus.TestProgress("2/9")
        val state = MainUiState(isRunning = true, activeRoute = route, selectedGuid = "node",
            isTesting = true, status = progress)
        val polled = state.observeConditions(route, null, true, false)
        assertEquals(progress, polled.status)
        assertEquals("node", polled.selectedGuid)
        assertEquals(MainStatus.Connected, polled.observeConditions(route, null, false, true).status)
        val idle = MainUiState().observeConditions(null, null, true, true)
        assertEquals(MainStatus.Testing, idle.status)
        assertEquals(MainStatus.Disconnected, idle.observeConditions(null, null, false, true).status)
    }

    @Test fun choosingARouteInterruptsTestsButTestingActionsDoNot() {
        val target = MatrixTarget("node", "strategy", "identity")
        listOf(ConnectionCenterAction.Select(target), ConnectionCenterAction.Connect(target),
            ConnectionCenterAction.ConnectBest).forEach { assertTrue(interruptsConditionTests(it)) }
        listOf(ConnectionCenterAction.TestAll, ConnectionCenterAction.TestNodes(setOf("node")),
            ConnectionCenterAction.Test(target), ConnectionCenterAction.Cancel,
            ConnectionCenterAction.Stop).forEach { assertFalse(interruptsConditionTests(it)) }
    }

    @Test fun staleTestCleanupCannotStopANewerLiveOwner() {
        val runtime = com.v2ray.ang.root.Zapret2RuntimeManager
        assertFalse(runtime.mayStopOwner("test:old", "live:new"))
        assertFalse(runtime.mayStopOwner("test:old", null))
        assertTrue(runtime.mayStopOwner("test:old", "test:old"))
        assertTrue(runtime.mayStopOwner(null, "live:new"))
        assertTrue(runtime.mayStopOwner(null, null))
    }

    @Test fun tlsWebsocketAndRealityAndXhttpExposeFourNormalAndBothWindowsZapretConditions() {
        listOf("ws" to "tls", "tcp" to "reality", "xhttp" to "tls").forEach { (network, security) ->
            val profile = ProfileItem.create(EConfigType.VLESS).apply {
                server = "example.com"; serverPort = "443"; this.network = network; this.security = security
            }
            val conditions = ConnectionStrategyManager.getCompatibleStrategies(profile)
            assertEquals(ConnectionStrategyManager.directStrategyIds, conditions.filter { it.isDirect }.map { it.id })
            assertTrue(conditions.any { it.id == Zapret2ProfileManager.TLS_GENERIC_ID })
            assertTrue(conditions.any { it.id == Zapret2ProfileManager.TLS_WS_ID })
            assertEquals(4, conditions.count { it.isDirect })
        }
        val slipnet = ConnectionStrategyManager.getCompatibleStrategies(ProfileItem.create(EConfigType.SLIPNET))
        assertEquals(listOf(ConnectionStrategyManager.SLIPNET_NATIVE_ID), slipnet.map { it.id })
    }

    @Test fun isolatedConditionOwnsItsSocksPortAndSniffingModeWithoutChangingOriginalConfig() {
        val raw = """{"inbounds":[],"outbounds":[{"protocol":"freedom"}]}"""
        listOf(false, true).forEach { routeOnly ->
            val rendered = JsonParser.parseString(IsolatedConditionProbe.render(raw, 19231, routeOnly)).asJsonObject
            val inbound = rendered.getAsJsonArray("inbounds").single().asJsonObject
            assertEquals("127.0.0.1", inbound["listen"].asString)
            assertEquals(19231, inbound["port"].asInt)
            assertEquals(routeOnly, inbound.getAsJsonObject("sniffing")["routeOnly"].asBoolean)
            assertEquals("socks", inbound["protocol"].asString)
            assertTrue(JsonParser.parseString(raw).asJsonObject.getAsJsonArray("inbounds").isEmpty)
        }
    }

    @Test fun diagnosticsDoNotExposeConnectionUrisCredentialsOrIds() {
        val diagnostic = ProfilePresentation.diagnostic("failure vless://private@server password=hidden 22222222-2222-2222-2222-222222222222")
        assertFalse(diagnostic.contains("private"))
        assertFalse(diagnostic.contains("hidden"))
        assertFalse(diagnostic.contains("22222222"))
        assertTrue(diagnostic.contains("failure"))
    }

    @Test fun connectBestRequiresCurrentPassingConditionAndNeverTreatsFailureAsConnected() {
        fun condition(id: String, status: ConnectionTestStatus?, elapsed: Long) = MatrixCondition(
            MatrixTarget("node", id, "current-identity"), ConnectionStrategyItem(id, id),
            status?.let { ConnectionLabResult("node", id, it, "egress", evidence = "egress_delay_ms=$elapsed", elapsedMillis = 1000 - elapsed) })
        val node = MatrixNode("node", "masked", false, listOf(
            condition("failed", ConnectionTestStatus.FAIL, 1), condition("unverified", null, 0),
            condition("slow", ConnectionTestStatus.PASS, 200), condition("fast", ConnectionTestStatus.PASS, 20)))
        assertEquals("fast", MatrixRanking.best(listOf(node))?.target?.strategyId)
        assertNull(MatrixRanking.best(listOf(node.copy(conditions = node.conditions.take(2)))))
    }
}
