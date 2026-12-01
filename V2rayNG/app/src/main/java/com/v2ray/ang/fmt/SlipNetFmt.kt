package com.v2ray.ang.fmt

import com.v2ray.ang.AppConfig
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import java.nio.charset.StandardCharsets
import java.util.Base64

/**
 * Host adapter for native SlipNet URIs.
 *
 * The URI is intentionally opaque to v2rayNG/V2App. The embedded SlipNet CLI
 * remains the protocol authority; this formatter only classifies, stores and
 * presents the profile safely.
 */
object SlipNetFmt {
    private const val DEFAULT_NAME = "SlipNet"
    private const val PROFILE_NAME_FIELD = 2
    private const val MIN_PROFILE_FIELDS = 11

    fun parse(raw: String): ProfileItem? {
        if (!isSupported(raw)) return null

        return ProfileItem.create(EConfigType.SLIPNET).apply {
            server = raw
            serverPort = AppConfig.PORT_SLIPNET
            remarks = displayName(raw)
        }
    }

    fun toUri(config: ProfileItem): String =
        config.server?.takeIf(::isSupported).orEmpty()

    fun isSupported(raw: String?): Boolean =
        raw?.startsWith(AppConfig.SLIPNET, ignoreCase = true) == true ||
            raw?.startsWith(AppConfig.SLIPNET_ENC, ignoreCase = true) == true

    fun displayName(raw: String?): String {
        if (raw == null || !raw.startsWith(AppConfig.SLIPNET, ignoreCase = true)) {
            return DEFAULT_NAME
        }

        return runCatching {
            val encoded = raw.substring(AppConfig.SLIPNET.length).filterNot(Char::isWhitespace)
            val padded = encoded + "=".repeat((4 - encoded.length % 4) % 4)
            val decoded = String(Base64.getDecoder().decode(padded), StandardCharsets.UTF_8)
            val fields = decoded.split('|')
            if (fields.size < MIN_PROFILE_FIELDS) return@runCatching DEFAULT_NAME

            fields[PROFILE_NAME_FIELD]
                .takeIf { it.isNotBlank() && it.none(Char::isISOControl) }
                ?: DEFAULT_NAME
        }.getOrDefault(DEFAULT_NAME)
    }
}
