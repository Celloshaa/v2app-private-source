package com.v2ray.ang.bypass

import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.fmt.SlipNetFmt

object ProfilePresentation {
    fun name(profile: ProfileItem): String = when {
        profile.configType == EConfigType.SLIPNET -> SlipNetFmt.displayName(profile.server)
        profile.remarks.contains("://") -> profile.configType.name
        else -> profile.remarks.filterNot { it.isISOControl() }.take(100).ifBlank { profile.configType.name }
    }
}
