package com.v2ray.ang.bypass

import java.util.concurrent.ConcurrentHashMap

enum class ConnectionTestStatus {
    IDLE,
    RUNNING,
    PASS,
    FAIL,
    ISOLATION_LIMITATION,
    CANCELLED,
}

data class ConnectionLabResult(
    val nodeId: String,
    val strategyId: String,
    val status: ConnectionTestStatus,
    val stage: String,
    val reason: String = "",
    val evidence: String = "",
    val elapsedMillis: Long = 0L,
)

data class RuntimeRoute(
    val nodeId: String,
    val strategyId: String,
    val requiresSlipNet: Boolean,
    val requiresZapret2: Boolean,
)

/**
 * Selected preference, last Smart Test result and current live route are deliberately
 * independent authorities. A previous PASS never means CONNECTED.
 */
object ConnectionRouteState {
    @Volatile
    private var liveRoute: RuntimeRoute? = null

    private val lastTests = ConcurrentHashMap<String, ConnectionLabResult>()

    fun currentRoute(): RuntimeRoute? = liveRoute

    fun markLive(route: RuntimeRoute) {
        liveRoute = route
    }

    fun clearLive() {
        liveRoute = null
    }

    fun isRouteRunning(nodeId: String, strategyId: String): Boolean {
        val route = liveRoute ?: return false
        return route.nodeId == nodeId && route.strategyId == strategyId
    }

    fun recordTest(result: ConnectionLabResult) {
        lastTests[testKey(result.nodeId, result.strategyId)] = result
    }

    fun lastTest(nodeId: String, strategyId: String): ConnectionLabResult? =
        lastTests[testKey(nodeId, strategyId)]

    private fun testKey(nodeId: String, strategyId: String) = "$nodeId\u0000$strategyId"
}
