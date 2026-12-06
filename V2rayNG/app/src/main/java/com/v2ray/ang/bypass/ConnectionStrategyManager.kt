package com.v2ray.ang.bypass

import com.v2ray.ang.AppConfig
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.handler.MmkvManager

data class ConnectionStrategyItem(
    val id: String,
    val name: String,
    val isDirect: Boolean = false,
    val isSlipNetNative: Boolean = false,
    val zapretProfile: Zapret2ProfileDefinition? = null,
)

object ConnectionStrategyManager {
    const val SLIPNET_NATIVE_ID = "builtin:slipnet:native:v1"
    const val DIRECT_IPV4_NORMAL_ID = "builtin:direct:ipv6off:normal:v1"
    const val DIRECT_IPV6_NORMAL_ID = "builtin:direct:ipv6on:normal:v1"
    const val DIRECT_IPV4_ROUTE_ONLY_ID = "builtin:direct:ipv6off:routeonly:v1"
    const val DIRECT_IPV6_ROUTE_ONLY_ID = "builtin:direct:ipv6on:routeonly:v1"

    private const val PREF_PREFIX = "v2app.connection_strategy."

    fun getCompatibleStrategies(profile: ProfileItem): List<ConnectionStrategyItem> {
        if (profile.configType == EConfigType.SLIPNET) {
            return listOf(
                ConnectionStrategyItem(
                    id = SLIPNET_NATIVE_ID,
                    name = "SlipNet · Native",
                    isSlipNetNative = true,
                ),
            )
        }

        val directId = currentDirectStrategyId()
        val result = mutableListOf(
            ConnectionStrategyItem(
                id = directId,
                name = directStrategyName(directId),
                isDirect = true,
            ),
        )
        if (isZapretEligibleNode(profile)) {
            Zapret2ProfileManager.getProfiles().forEach { zapret ->
                result += ConnectionStrategyItem(
                    id = zapret.id,
                    name = zapret.name,
                    zapretProfile = zapret,
                )
            }
        }
        return result
    }

    fun getPreferredStrategyId(guid: String, profile: ProfileItem): String {
        if (profile.configType == EConfigType.SLIPNET) return SLIPNET_NATIVE_ID

        val stored = MmkvManager.decodeSettingsString(preferenceKey(guid)).orEmpty()
        if (isDirectStrategy(stored)) return currentDirectStrategyId()
        if ((Zapret2ProfileManager.find(stored) != null) && isZapretEligibleNode(profile)) return stored
        return currentDirectStrategyId()
    }

    fun setPreferredStrategyId(guid: String, profile: ProfileItem, strategyId: String): Boolean {
        val normalized = when {
            profile.configType == EConfigType.SLIPNET && strategyId == SLIPNET_NATIVE_ID -> SLIPNET_NATIVE_ID
            isDirectStrategy(strategyId) -> currentDirectStrategyId()
            (Zapret2ProfileManager.find(strategyId) != null) && isZapretEligibleNode(profile) -> strategyId
            else -> return false
        }
        return MmkvManager.encodeSettings(preferenceKey(guid), normalized)
    }

    fun isZapretStrategy(strategyId: String): Boolean = (Zapret2ProfileManager.find(strategyId) != null)

    fun displayName(strategyId: String): String =
        when {
            strategyId == SLIPNET_NATIVE_ID -> "SlipNet · Native"
            isDirectStrategy(strategyId) -> directStrategyName(strategyId)
            else -> Zapret2ProfileManager.find(strategyId)?.name ?: strategyId
        }

    fun isDirectStrategy(strategyId: String): Boolean =
        strategyId == DIRECT_IPV4_NORMAL_ID ||
            strategyId == DIRECT_IPV6_NORMAL_ID ||
            strategyId == DIRECT_IPV4_ROUTE_ONLY_ID ||
            strategyId == DIRECT_IPV6_ROUTE_ONLY_ID

    fun currentDirectStrategyId(): String {
        val routeOnly = MmkvManager.decodeSettingsBool(AppConfig.PREF_ROUTE_ONLY_ENABLED, false)
        val ipv6 = MmkvManager.decodeSettingsBool(AppConfig.PREF_IPV6_ENABLED, false)
        return directStrategyId(routeOnly, ipv6)
    }

    fun directStrategyId(routeOnly: Boolean, ipv6: Boolean): String =
        when {
            routeOnly && ipv6 -> DIRECT_IPV6_ROUTE_ONLY_ID
            routeOnly -> DIRECT_IPV4_ROUTE_ONLY_ID
            ipv6 -> DIRECT_IPV6_NORMAL_ID
            else -> DIRECT_IPV4_NORMAL_ID
        }

    fun isZapretEligibleNode(profile: ProfileItem): Boolean {
        if (profile.configType == EConfigType.SLIPNET) return false
        val port = profile.serverPort?.toIntOrNull() ?: return false
        if (port !in 1..65535) return false

        val network = profile.network?.trim()?.lowercase().orEmpty().ifBlank { "tcp" }
        if (network !in setOf("tcp", "raw", "ws", "xhttp", "grpc", "httpupgrade", "http")) return false

        val security = profile.security?.trim()?.lowercase().orEmpty()
        return security == "tls" || security == "reality"
    }

    private fun preferenceKey(guid: String) = PREF_PREFIX + guid

    private fun directStrategyName(strategyId: String): String =
        when (strategyId) {
            DIRECT_IPV6_NORMAL_ID -> "Direct · IPv6 on · Normal"
            DIRECT_IPV4_ROUTE_ONLY_ID -> "Direct · IPv6 off · Route-only"
            DIRECT_IPV6_ROUTE_ONLY_ID -> "Direct · IPv6 on · Route-only"
            else -> "Direct · IPv6 off · Normal"
        }
}
