package com.v2ray.ang.fmt

import com.v2ray.ang.AppConfig
import com.v2ray.ang.enums.EConfigType
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertNull
import org.junit.jupiter.api.Test
import java.util.Base64

class SlipNetFmtTest {

    @Test
    fun parsePreservesOpaqueUriExactly() {
        val raw = plainUri("V2App SlipNet") + "  \n"

        val profile = SlipNetFmt.parse(raw)

        requireNotNull(profile)
        assertEquals(EConfigType.SLIPNET, profile.configType)
        assertEquals(raw, profile.server)
        assertEquals(AppConfig.PORT_SLIPNET, profile.serverPort)
        assertEquals("V2App SlipNet", profile.remarks)
        assertEquals(raw, SlipNetFmt.toUri(profile))
    }

    @Test
    fun encryptedUriRemainsOpaque() {
        val raw = "slipnet-enc://opaque-encrypted-payload"

        val profile = SlipNetFmt.parse(raw)

        requireNotNull(profile)
        assertEquals(raw, profile.server)
        assertEquals("SlipNet", profile.remarks)
        assertEquals(raw, SlipNetFmt.toUri(profile))
    }

    @Test
    fun unrelatedSchemeIsRejected() {
        assertNull(SlipNetFmt.parse("vless://example"))
    }

    private fun plainUri(name: String): String {
        val fields = listOf(
            "18",
            "dnstt",
            name,
            "t.example.com",
            "8.8.8.8:53:0",
            "0",
            "30",
            "bbr",
            "10880",
            "127.0.0.1",
            "0",
            "001122",
        )
        val encoded = Base64.getEncoder().encodeToString(fields.joinToString("|").toByteArray())
        return AppConfig.SLIPNET + encoded
    }
}
