package com.v2ray.ang.bypass

import android.content.Context
import com.v2ray.ang.core.CoreConfigManager
import com.v2ray.ang.core.CoreNativeManager
import com.v2ray.ang.core.SlipNetRuntimeManager
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.handler.SettingsManager
import com.v2ray.ang.root.Zapret2RuntimeManager
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.withContext
import java.util.UUID

/**
 * Strategy-aware Smart Test that never changes the selected/live route.
 *
 * Direct uses the existing isolated core measurement. Zapret2 owns a loopback relay,
 * a bound source port and an NFQUEUE rule scoped to that exact flow. If an existing
 * native owner cannot be isolated, the result says so instead of touching it.
 */
object ConnectionLabManager {
    suspend fun test(
        context: Context,
        nodeId: String,
        strategyId: String,
        standardLatency: Boolean = false,
    ): ConnectionLabResult = withContext(Dispatchers.IO) {
        val startedAt = System.currentTimeMillis()
        val node = MmkvManager.decodeServerConfig(nodeId)
            ?: return@withContext finish(
                ConnectionLabResult(nodeId, strategyId, ConnectionTestStatus.FAIL, "prepare", "Node is unavailable."),
            )

        val compatible = ConnectionStrategyManager.getCompatibleStrategies(node)
            .firstOrNull { it.id == strategyId }
            ?: return@withContext finish(
                ConnectionLabResult(nodeId, strategyId, ConnectionTestStatus.FAIL, "prepare", "Strategy is not compatible with this node."),
            )

        if (compatible.isDirect && ConnectionRouteState.currentRoute()?.requiresZapret2 == true) {
            return@withContext limitation(nodeId, strategyId, startedAt,
                "A live packet-filter route cannot be isolated from a Direct measurement.")
        }

        ConnectionRouteState.recordTest(
            ConnectionLabResult(nodeId, strategyId, ConnectionTestStatus.RUNNING, "prepare"),
        )

        var relay: Zapret2FlowRelay? = null
        var zapretOwnerId: String? = null
        var ownsSlipNet = false

        try {
            currentCoroutineContext().ensureActive()

            val profileOverride = when {
                compatible.isDirect -> null

                compatible.isSlipNetNative -> {
                    val live = ConnectionRouteState.currentRoute()
                    val bridgeReady = SlipNetRuntimeManager.isBridgeReady()

                    if (live?.requiresSlipNet == true) {
                        if (live.nodeId != nodeId) {
                            return@withContext limitation(
                                nodeId,
                                strategyId,
                                startedAt,
                                "SlipNet runtime is owned by another live route.",
                            )
                        }
                        if (!bridgeReady) {
                            return@withContext failure(
                                nodeId,
                                strategyId,
                                startedAt,
                                "slipnet_bridge",
                                "The live SlipNet route does not expose a ready SOCKS bridge.",
                            )
                        }
                    } else if (bridgeReady) {
                        return@withContext limitation(
                            nodeId,
                            strategyId,
                            startedAt,
                            "SlipNet bridge is already owned outside this Smart Test.",
                        )
                    } else {
                        val start = SlipNetRuntimeManager.start(context, node)
                        if (!start.success) {
                            return@withContext failure(nodeId, strategyId, startedAt, "slipnet_start", start.message)
                        }
                        ownsSlipNet = true
                    }
                    null
                }

                compatible.zapretProfile != null -> {
                    relay = runCatching { Zapret2FlowRelay.reserve(node) }.getOrElse {
                        return@withContext failure(nodeId, strategyId, startedAt, "relay_reserve", it.message ?: it.javaClass.simpleName)
                    }

                    val ownerId = "test:$nodeId:$strategyId:${UUID.randomUUID()}"
                    val zapret = Zapret2RuntimeManager.start(
                        context = context,
                        nodeId = nodeId,
                        node = node,
                        profile = compatible.zapretProfile,
                        ownedSourcePorts = listOf(relay!!.ownedSourcePort),
                        testSession = true,
                        ownerId = ownerId,
                        replaceExisting = false,
                    )
                    if (!zapret.success) {
                        return@withContext if (zapret.message.contains("already owned", ignoreCase = true)) {
                            limitation(nodeId, strategyId, startedAt, zapret.message)
                        } else {
                            failure(nodeId, strategyId, startedAt, "zapret_start", zapret.message)
                        }
                    }
                    zapretOwnerId = ownerId
                    relay!!.start()
                    Zapret2FlowRelay.buildRelayProfile(node, relay!!.listenPort)
                }

                else -> null
            }

            currentCoroutineContext().ensureActive()
            val config = CoreConfigManager.getV2rayConfig4Speedtest(context, nodeId, profileOverride)
            if (!config.status) {
                return@withContext failure(
                    nodeId,
                    strategyId,
                    startedAt,
                    "config",
                    config.errorMessage.ifBlank { "Failed to build isolated test configuration." },
                )
            }

            currentCoroutineContext().ensureActive()
            val delay = if (standardLatency) {
                CoreNativeManager.measureOutboundDelay(config.content, SettingsManager.getDelayTestUrl())
            } else IsolatedConditionProbe.measure(context, config.content, strategyId, SettingsManager.getDelayTestUrl())
            currentCoroutineContext().ensureActive()
            if (delay < 0) {
                failure(nodeId, strategyId, startedAt, "egress", "Validated egress probe failed.")
            } else {
                finish(
                    ConnectionLabResult(
                        nodeId = nodeId,
                        strategyId = strategyId,
                        status = ConnectionTestStatus.PASS,
                        stage = "accepted",
                        evidence = "egress_delay_ms=$delay",
                        elapsedMillis = System.currentTimeMillis() - startedAt,
                    ),
                )
            }
        } catch (cancelled: kotlinx.coroutines.CancellationException) {
            finish(
                ConnectionLabResult(
                    nodeId = nodeId,
                    strategyId = strategyId,
                    status = ConnectionTestStatus.CANCELLED,
                    stage = "cancelled",
                    reason = "Smart Test was cancelled.",
                    elapsedMillis = System.currentTimeMillis() - startedAt,
                ),
            )
            throw cancelled
        } catch (e: Exception) {
            failure(nodeId, strategyId, startedAt, "exception", e.message ?: e.javaClass.simpleName)
        } finally {
            relay?.close()
            zapretOwnerId?.let { Zapret2RuntimeManager.stop(context, it) }
            if (ownsSlipNet) SlipNetRuntimeManager.stop()
        }
    }

    private fun limitation(
        nodeId: String,
        strategyId: String,
        startedAt: Long,
        reason: String,
    ) = finish(
        ConnectionLabResult(
            nodeId = nodeId,
            strategyId = strategyId,
            status = ConnectionTestStatus.ISOLATION_LIMITATION,
            stage = "isolation",
            reason = reason,
            elapsedMillis = System.currentTimeMillis() - startedAt,
        ),
    )

    private fun failure(
        nodeId: String,
        strategyId: String,
        startedAt: Long,
        stage: String,
        reason: String,
    ) = finish(
        ConnectionLabResult(
            nodeId = nodeId,
            strategyId = strategyId,
            status = ConnectionTestStatus.FAIL,
            stage = stage,
            reason = reason,
            elapsedMillis = System.currentTimeMillis() - startedAt,
        ),
    )

    private fun finish(result: ConnectionLabResult): ConnectionLabResult {
        ConnectionRouteState.recordTest(result)
        return result
    }
}
