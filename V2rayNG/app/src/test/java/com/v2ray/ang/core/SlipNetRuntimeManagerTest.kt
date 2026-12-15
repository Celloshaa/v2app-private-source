package com.v2ray.ang.core

import com.v2ray.ang.AppConfig
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Test

class SlipNetRuntimeManagerTest {

    @Test
    fun compatibilityConnectCommandUsesCanonicalLoopbackBridgeAndPreservesRawUri() {
        val raw = "slipnet://opaque-payload"

        val command = SlipNetRuntimeManager.buildConnectCommand(
            binaryPath = "/native/libslipnet_exec.so",
            rawUri = raw,
        )

        assertEquals(
            listOf(
                "/native/libslipnet_exec.so",
                "--host",
                AppConfig.LOOPBACK,
                "--port",
                AppConfig.PORT_SLIPNET,
                raw,
            ),
            command,
        )
        assertEquals("10880", AppConfig.PORT_SLIPNET)
        assertEquals("10809", AppConfig.PORT_SOCKS)
    }

    @Test
    fun connectCommandProjectsWindowsAuthorityOverridesWithoutParsingUri() {
        val raw = "slipnet-enc://opaque-payload"
        val profile = ProfileItem.create(EConfigType.SLIPNET).apply {
            server = raw
            slipNetDns = "9.9.9.9"
            slipNetDirect = true
            slipNetHost = "0.0.0.0"
            slipNetPort = 39110
            slipNetUtls = "Chrome_120"
            slipNetMaxQuerySize = 80
            slipNetMaxQnameLen = 120
            slipNetResolverMode = "fast"
            slipNetSpreadCount = 2
            slipNetVayRecordType = "txt"
            slipNetVayRps = 0
            slipNetVayDnsttCompat = true
            slipNetVayIdleTimeout = 30
            slipNetVayKeepalive = 15
            slipNetVayUdpTimeout = 900
            slipNetVayMaxLabels = 0
            slipNetVayClientIdSize = 4
        }

        assertEquals(
            listOf(
                "/native/libslipnet_exec.so",
                "--host", "0.0.0.0",
                "--port", "39110",
                "--dns", "9.9.9.9",
                "--direct",
                "--utls", "Chrome_120",
                "--max-query-size", "80",
                "--max-qname-len", "120",
                "--resolver-mode", "fast",
                "--spread-count", "2",
                "--vaydns-record-type", "txt",
                "--vaydns-rps", "0",
                "--vaydns-dnstt-compat",
                "--vaydns-idle-timeout", "30",
                "--vaydns-keepalive", "15",
                "--vaydns-udp-timeout", "900",
                "--vaydns-max-labels", "0",
                "--vaydns-client-id-size", "4",
                raw,
            ),
            SlipNetRuntimeManager.buildConnectCommand("/native/libslipnet_exec.so", profile),
        )
        assertEquals(AppConfig.LOOPBACK, SlipNetRuntimeManager.bridgeHost(profile))
        assertEquals(39110, SlipNetRuntimeManager.bridgePort(profile))
    }

    @Test
    fun defaultScannerDelegatesResolverRepositoryToPinnedCli() {
        val raw = "slipnet://opaque-payload"
        val profile = ProfileItem.create(EConfigType.SLIPNET).apply { server = raw }

        val command = SlipNetRuntimeManager.buildScanCommand(
            binaryPath = "/native/libslipnet_exec.so",
            profile = profile,
            options = SlipNetRuntimeManager.ScanOptions(),
            resolverPath = null,
            outputPath = "/tmp/results.txt",
        )

        assertEquals(
            listOf(
                "/native/libslipnet_exec.so",
                "scan",
                "--config", raw,
                "--output", "/tmp/results.txt",
            ),
            command,
        )
        assertFalse(command.contains("--ip"))
        assertFalse(command.contains("--ips"))
    }
}
