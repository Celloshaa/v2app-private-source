package com.v2ray.ang.bypass

import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.fmt.SlipNetFmt

object ProfilePresentation {
    fun diagnostic(text: String): String = text
        .replace(Regex("(?i)[a-z][a-z0-9+.-]*://\\S+"), "<redacted-uri>")
        .replace(Regex("(?i)(password|passwd|token|secret)\\s*[:=]\\s*\\S+"), "$1=<redacted>")
        .replace(Regex("(?i)[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}"), "<redacted-id>")
        .takeLast(1200)

    fun name(profile: ProfileItem): String = when {
        profile.configType == EConfigType.SLIPNET -> SlipNetFmt.displayName(profile.server)
        profile.remarks.contains("://") -> profile.configType.name
        else -> profile.remarks.filterNot { it.isISOControl() }.take(100).ifBlank { profile.configType.name }
    }
}
