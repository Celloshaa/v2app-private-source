package com.v2ray.ang.bypass

import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.util.JsonUtil
import java.io.Serializable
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
) : Serializable {
    val displayDelayMillis: Long? get() = realDelayMillis ?: if (status == ConnectionTestStatus.PASS)
        evidence.substringAfter("tcp_delay_ms=", "").substringBefore(' ').toLongOrNull()?.takeIf { it >= 0 }
    else null

    /** Measured HTTP request latency, excluding native setup and teardown. */
    val realDelayMillis: Long? get() = if (status == ConnectionTestStatus.PASS)
        evidence.substringAfter("egress_delay_ms=", "").substringBefore(' ').toLongOrNull()?.takeIf { it >= 0 }
    else null
}

data class RuntimeRoute(
    val nodeId: String,
    val strategyId: String,
    val requiresSlipNet: Boolean,
    val requiresZapret2: Boolean,
) : Serializable

/**
 * Selected preference, last Smart Test result and current live route are deliberately
 * independent authorities. A previous PASS never means CONNECTED.
 *
 * Runtime/test state is stored through the app's existing MMKV MULTI_PROCESS_MODE so
 * main, :daemon and :tasks observe one authority. In-memory values are only a JVM-test
 * fallback when MMKV is unavailable.
 */
object ConnectionRouteState {
    private const val PREF_LIVE_ROUTE = "v2app.runtime_route"
    private const val PREF_TEST_PREFIX = "v2app.connection_test."

    @Volatile
    private var liveRouteFallback: RuntimeRoute? = null

    private val testFallback = ConcurrentHashMap<String, ConnectionLabResult>()

    fun currentRoute(): RuntimeRoute? =
        runCatching { MmkvManager.decodeSettingsString(PREF_LIVE_ROUTE) }
            .fold(
                onSuccess = { raw ->
                    if (raw.isNullOrBlank()) {
                        null
                    } else {
                        JsonUtil.fromJsonSafe(raw, RuntimeRoute::class.java)
                    }
                },
                onFailure = { liveRouteFallback },
            )

    fun markLive(route: RuntimeRoute) {
        liveRouteFallback = route
        runCatching {
            MmkvManager.encodeSettings(PREF_LIVE_ROUTE, JsonUtil.toJson(route))
        }
    }

    fun clearLive() {
        liveRouteFallback = null
        runCatching {
            MmkvManager.encodeSettings(PREF_LIVE_ROUTE, "")
        }
    }

    fun isRouteRunning(nodeId: String, strategyId: String): Boolean {
        val route = currentRoute() ?: return false
        return route.nodeId == nodeId && route.strategyId == strategyId
    }

    fun recordTest(result: ConnectionLabResult) {
        val key = testKey(result.nodeId, result.strategyId)
        testFallback[key] = result
        runCatching {
            MmkvManager.encodeSettings(key, JsonUtil.toJson(result))
        }
    }

    fun lastTest(nodeId: String, strategyId: String): ConnectionLabResult? {
        val key = testKey(nodeId, strategyId)
        return runCatching { MmkvManager.decodeSettingsString(key) }
            .fold(
                onSuccess = { raw ->
                    if (raw.isNullOrBlank()) {
                        null
                    } else {
                        JsonUtil.fromJsonSafe(raw, ConnectionLabResult::class.java)
                    }
                },
                onFailure = { testFallback[key] },
            )
    }

    private fun testKey(nodeId: String, strategyId: String) =
        "$PREF_TEST_PREFIX$nodeId.$strategyId"
}
