package com.v2ray.ang.bypass

import com.v2ray.ang.AngApplication
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.fmt.VlessFmt
import com.v2ray.ang.fmt.VmessFmt
import com.v2ray.ang.fmt.TrojanFmt
import com.v2ray.ang.util.JsonUtil
import java.security.MessageDigest
import java.net.URLDecoder

/** Seed labels assign policy only at trusted seed loading; runtime labels have no authority. */
object PrivateDefaultRuntimePolicy {
    private val earlyDataBySeed = mapOf(
        "03-cdn-ws-domain" to 2048,
        "10-true-fronting-ws" to 2048,
        "11-cdn-ws-v6-origin" to 2560,
    )
    private val policies: Map<String, Int> by lazy {
        runCatching {
            AngApplication.application.assets.open("defaults/default-imports.txt")
                .bufferedReader().useLines { lines -> buildPolicies(lines.toList()) }
        }.getOrDefault(emptyMap())
    }

    fun functionalIdentity(profile: ProfileItem): String {
        val canonical = profile.duplicateIdentity().copy(
            server = profile.server?.lowercase()?.trimEnd('.'),
            network = profile.network?.lowercase().orEmpty().ifBlank { "tcp" },
            security = profile.security?.lowercase().orEmpty(),
        )
        return MessageDigest.getInstance("SHA-256").digest(JsonUtil.toJson(canonical).toByteArray())
            .joinToString("") { "%02x".format(it) }
    }

    fun buildPolicies(seedLines: List<String>): Map<String, Int> = buildMap {
        seedLines.forEach { line ->
            val raw = line.trim()
            val seed = runCatching {
                when {
                    raw.startsWith("vless://") -> VlessFmt.parse(raw)
                    raw.startsWith("vmess://") -> VmessFmt.parse(raw)
                    raw.startsWith("trojan://") -> TrojanFmt.parse(raw)
                    else -> null
                }
            }.getOrNull() ?: return@forEach
            val value = earlyDataBySeed[seed.remarks] ?: return@forEach
            if (seed.network.equals("ws", true)) put(functionalIdentity(seed), value)
        }
    }

    fun wsEarlyData(profile: ProfileItem, authority: Map<String, Int> = policies): Int =
        if (profile.network.equals("ws", true)) authority[functionalIdentity(profile)] ?: 0 else 0

    /** Pinned Xray consumes ed from the path query, then removes it before the WS handshake. */
    fun wsPathWithEarlyData(path: String?, bytes: Int): String {
        require(bytes > 0)
        val original = path.orEmpty().ifBlank { "/" }
        val base = original.substringBefore('#')
        val fragment = original.substringAfter('#', "").let { if ('#' in original) "#$it" else "" }
        val query = base.substringAfter('?', "").split('&').filter { parameter ->
            parameter.isNotEmpty() && runCatching {
                URLDecoder.decode(parameter.substringBefore('='), "UTF-8") != "ed"
            }.getOrDefault(true)
        }
        return base.substringBefore('?') + "?" + (query + "ed=$bytes").joinToString("&") + fragment
    }
}
