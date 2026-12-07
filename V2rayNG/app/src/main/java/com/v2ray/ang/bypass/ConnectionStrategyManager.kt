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

    fun hasPreferredStrategy(guid: String): Boolean =
        !MmkvManager.decodeSettingsString(preferenceKey(guid)).isNullOrBlank()

    fun defaultZapretStrategyId(profile: ProfileItem, hasPreference: Boolean, rootAvailable: Boolean): String? =
        if (!hasPreference && rootAvailable && isZapretEligibleNode(profile)) Zapret2ProfileManager.TLS_MULTISPLIT_ID else null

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

        val result = directStrategyIds.map { id ->
            ConnectionStrategyItem(id = id, name = directStrategyName(id), isDirect = true)
        }.toMutableList()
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
            isDirectStrategy(strategyId) -> strategyId
            (Zapret2ProfileManager.find(strategyId) != null) && isZapretEligibleNode(profile) -> strategyId
            else -> return false
        }
        if (isDirectStrategy(normalized)) {
            // These are the Windows Direct condition preferences, applied only on user selection.
            // Isolated Smart Tests render their own condition and never write these settings.
            MmkvManager.encodeSettings(AppConfig.PREF_ROUTE_ONLY_ENABLED, directRouteOnly(normalized))
            MmkvManager.encodeSettings(AppConfig.PREF_IPV6_ENABLED, directIpv6(normalized))
        }
        if (isZapretStrategy(normalized)) {
            // Zapret's proven data path owns root routing and resolves the endpoint
            // before dialing, without the DNS-hosts Happy Eyeballs path.
            MmkvManager.encodeSettings(AppConfig.PREF_ROOT_MODE_ENABLE, true)
            MmkvManager.encodeSettings(AppConfig.PREF_OUTBOUND_DOMAIN_RESOLVE_METHOD,
                AppConfig.DEFAULT_OUTBOUND_DOMAIN_RESOLVE_METHOD)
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

    val directStrategyIds: List<String> = listOf(DIRECT_IPV4_NORMAL_ID, DIRECT_IPV6_NORMAL_ID,
        DIRECT_IPV4_ROUTE_ONLY_ID, DIRECT_IPV6_ROUTE_ONLY_ID)

    fun directRouteOnly(id: String): Boolean = id == DIRECT_IPV4_ROUTE_ONLY_ID || id == DIRECT_IPV6_ROUTE_ONLY_ID
    fun directIpv6(id: String): Boolean = id == DIRECT_IPV6_NORMAL_ID || id == DIRECT_IPV6_ROUTE_ONLY_ID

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
