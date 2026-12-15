package com.v2ray.ang.bypass

import com.v2ray.ang.AppConfig
import com.v2ray.ang.core.CoreOutboundBuilder
import com.v2ray.ang.handler.NotificationManager
import com.v2ray.ang.handler.SessionTrafficUsage
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.root.Zapret2RuntimeManager
import com.v2ray.ang.root.RootProxyManager
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test

class ConnectionParityContractTest {
    @Test
    fun freshInstallDefaultsEnableSerialResolutionAndTrafficStats() {
        assertEquals("2", AppConfig.DEFAULT_OUTBOUND_DOMAIN_RESOLVE_METHOD)
        assertTrue(AppConfig.DEFAULT_SPEED_ENABLED)
        assertEquals("https://1.1.1.1/dns-query", AppConfig.DNS_PROXY)
    }

    @Test
    fun sessionUsageAccumulatesResetOnReadDeltasAndStartsFresh() {
        val usage = SessionTrafficUsage()
        usage.add(120, 2048)
        usage.add(80, 4096)
        usage.add(0, 0)
        assertEquals(200L, usage.uplink)
        assertEquals(6144L, usage.downlink)
        val nextSession = SessionTrafficUsage()
        assertEquals(0L, nextSession.uplink)
        assertEquals(0L, nextSession.downlink)
    }

    @Test
    fun speedNotificationBacksOffOnlyWhileIdle() {
        assertEquals(3_000L, NotificationManager.nextQueryIntervalMs(0))
        assertEquals(15_000L, NotificationManager.nextQueryIntervalMs(1))
        assertEquals(15_000L, NotificationManager.nextQueryIntervalMs(2))
        assertEquals(30_000L, NotificationManager.nextQueryIntervalMs(3))
        assertEquals(30_000L, NotificationManager.nextQueryIntervalMs(99))
    }

    @Test
    fun windowsZapretBuiltInsProduceExactProductionArguments() {
        val generic = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID))
        val ws = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_WS_ID))

        assertEquals(
            listOf(
                "--payload=tls_client_hello",
                "--lua-desync=tcpseg:pos=0,midsld:ip_id=rnd:repeats=260",
            ),
            Zapret2ProfileManager.buildStrategyArguments(generic),
        )
        assertEquals(
            listOf(
                "--payload=tls_client_hello",
                "--lua-desync=tcpseg:pos=0,1:ip_id=rnd:repeats=260",
            ),
            Zapret2ProfileManager.buildStrategyArguments(ws),
        )
    }

    @Test
    fun privilegedDesyncValidationRejectsUnsupportedOrInjectedInput() {
        val base = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID))

        val unsupported = base.copy(luaDesync = listOf("os_execute:cmd=x"))
        assertFalse(Zapret2ProfileManager.validate(unsupported).success)

        val injectedPayload = base.copy(payload = "tls_client_hello;reboot")
        assertFalse(Zapret2ProfileManager.validate(injectedPayload).success)

        val valid = base.copy(luaDesync = listOf("tcpseg:pos=0,midsld:ip_id=rnd:repeats=260"))
        assertTrue(Zapret2ProfileManager.validate(valid).success)
    }

    @Test
    fun decoyDialModeStaysSeparateFromRealTlsIdentity() {
        val profile = ProfileItem.create(EConfigType.VLESS).apply {
            server = "188.114.99.0"
            serverPort = "8443"
            network = "ws"
            security = "tls"
            sni = "xray-cdn.7a8.ir"
            host = "xray-cdn.7a8.ir"
            dialMode = "Decoy222.auto.chatgpt.com"
        }
        val outbound = requireNotNull(CoreOutboundBuilder.createInitOutbound(EConfigType.VLESS))
        outbound.streamSettings?.network = "ws"

        CoreOutboundBuilder.applyProfileDialMode(outbound, profile)

        assertEquals("Decoy222.auto.chatgpt.com", outbound.streamSettings?.sockopt?.dialMode)
        assertEquals("xray-cdn.7a8.ir", profile.sni)
        assertEquals("xray-cdn.7a8.ir", profile.host)
        assertEquals("188.114.99.0", profile.server)
    }

    @Test
    fun decoyDialModeSkipsUdpOnlyProfiles() {
        val profile = ProfileItem.create(EConfigType.HYSTERIA2).apply {
            dialMode = "Decoy222.auto.chatgpt.com"
        }
        val outbound = requireNotNull(CoreOutboundBuilder.createInitOutbound(EConfigType.HYSTERIA2))

        CoreOutboundBuilder.applyProfileDialMode(outbound, profile)

        assertEquals(null, outbound.streamSettings?.sockopt?.dialMode)
    }

    @Test
    fun domainCapabilityTargetsCoverH2GrpcRealityAndDecoySeparately() {
        val h2 = ProfileItem.create(EConfigType.VLESS).apply {
            server = "203.0.113.10"
            serverPort = "443"
            network = "http"
            security = "tls"
            sni = "origin.example.com"
            host = "origin.example.com"
        }
        val h2Targets = DomainCandidateResolver.targets(h2)
        assertTrue(DomainCandidateField.SNI in h2Targets)
        assertTrue(DomainCandidateField.HOST in h2Targets)
        assertTrue(DomainCandidateField.DIAL_MODE in h2Targets)

        val xhttp = h2.copy(network = "xhttp")
        assertTrue(DomainCandidateField.SNI in DomainCandidateResolver.targets(xhttp))
        assertTrue(DomainCandidateField.HOST in DomainCandidateResolver.targets(xhttp))

        val httpUpgrade = h2.copy(network = "httpupgrade")
        assertTrue(DomainCandidateField.SNI in DomainCandidateResolver.targets(httpUpgrade))
        assertTrue(DomainCandidateField.HOST in DomainCandidateResolver.targets(httpUpgrade))

        val grpc = h2.copy(network = "grpc")
        assertTrue(DomainCandidateField.GRPC_AUTHORITY in DomainCandidateResolver.targets(grpc))

        val reality = h2.copy(network = "ws", security = "reality")
        val realityTargets = DomainCandidateResolver.targets(reality)
        assertFalse(DomainCandidateField.SNI in realityTargets)
        assertTrue(DomainCandidateField.HOST in realityTargets)
        assertTrue(DomainCandidateField.DIAL_MODE in realityTargets)
    }

    @Test
    fun decoyCandidateCopyChangesOnlyDialModeAndPreservesRealIdentity() {
        val source = ProfileItem.create(EConfigType.VLESS).apply {
            server = "188.114.99.0"
            serverPort = "443"
            network = "ws"
            security = "tls"
            sni = "real.example.com"
            host = "real.example.com"
            authority = "real-grpc.example.com"
        }

        val copy = DomainCandidateResolver.candidateCopy(
            source,
            DomainCandidateField.DIAL_MODE,
            "chatgpt.com",
        )

        assertEquals("Decoy222.auto.chatgpt.com", copy.dialMode)
        assertEquals(source.server, copy.server)
        assertEquals(source.sni, copy.sni)
        assertEquals(source.host, copy.host)
        assertEquals(source.authority, copy.authority)
        assertEquals(null, source.dialMode)
    }

    @Test
    fun dialModeCapabilityMatchesCoreTransportExclusions() {
        val base = ProfileItem.create(EConfigType.VLESS).apply {
            network = "ws"
        }
        assertTrue(CoreOutboundBuilder.supportsProfileDialMode(base))
        assertFalse(CoreOutboundBuilder.supportsProfileDialMode(base.copy(network = "kcp")))
        assertFalse(
            CoreOutboundBuilder.supportsProfileDialMode(
                ProfileItem.create(EConfigType.HYSTERIA2),
            ),
        )
        assertFalse(
            DomainCandidateField.DIAL_MODE in
                DomainCandidateResolver.targets(ProfileItem.create(EConfigType.HYSTERIA2)),
        )
    }

    @Test
    fun manualDomainListsNormalizeAndDeduplicateWithoutBlindExpansion() {
        assertEquals(
            listOf("one.example.com", "two.example.com", "three.example.com"),
            DomainCandidateResolver.normalizeList(
                " One.Example.com, two.example.com\ninvalid  1.1.1.1;three.example.com;one.example.com ",
            ),
        )
    }

    @Test
    fun providerFeedParserKeepsOnlyConcreteDomains() {
        val parsed = DomainProviderRegistry.parseProviderFeed(
            """
            # comment
            domain:cloudflare.com @cn
            full:www.cloudflare.com
            include:cloudflare-cn
            regexp:^foo\\.example$
            keyword:cloud
            cloudflare.com
            """.trimIndent(),
        )

        assertEquals(listOf("cloudflare.com", "www.cloudflare.com"), parsed)
    }

    @Test
    fun providerCidrMatcherSupportsIpv4AndIpv6() {
        assertTrue(DomainProviderRegistry.ipInCidr("104.16.12.34", "104.16.0.0/13"))
        assertFalse(DomainProviderRegistry.ipInCidr("8.8.8.8", "104.16.0.0/13"))
        assertTrue(DomainProviderRegistry.ipInCidr("2606:4700:4700::1111", "2606:4700::/32"))
        assertFalse(DomainProviderRegistry.ipInCidr("2001:4860:4860::8888", "2606:4700::/32"))
    }

    @Test
    fun zapretEligibilityMatchesWindowsTlsTcpLikeBoundary() {
        val eligible = ProfileItem.create(EConfigType.VLESS).apply {
            server = "example.com"
            serverPort = "443"
            network = "ws"
            security = "tls"
        }
        assertTrue(ConnectionStrategyManager.isZapretEligibleNode(eligible))

        assertFalse(ConnectionStrategyManager.isZapretEligibleNode(eligible.copy(network = "kcp")))
        assertFalse(ConnectionStrategyManager.isZapretEligibleNode(eligible.copy(security = "")))
        assertFalse(ConnectionStrategyManager.isZapretEligibleNode(eligible.copy(serverPort = "0")))
        assertFalse(
            ConnectionStrategyManager.isZapretEligibleNode(
                ProfileItem.create(EConfigType.SLIPNET).apply {
                    server = "slipnet://opaque"
                    serverPort = AppConfig.PORT_SLIPNET
                },
            ),
        )
    }

    @Test
    fun directStrategyIdentityTracksIpv6AndRouteOnlyIndependently() {
        assertEquals(
            ConnectionStrategyManager.DIRECT_IPV4_NORMAL_ID,
            ConnectionStrategyManager.directStrategyId(routeOnly = false, ipv6 = false),
        )
        assertEquals(
            ConnectionStrategyManager.DIRECT_IPV6_NORMAL_ID,
            ConnectionStrategyManager.directStrategyId(routeOnly = false, ipv6 = true),
        )
        assertEquals(
            ConnectionStrategyManager.DIRECT_IPV4_ROUTE_ONLY_ID,
            ConnectionStrategyManager.directStrategyId(routeOnly = true, ipv6 = false),
        )
        assertEquals(
            ConnectionStrategyManager.DIRECT_IPV6_ROUTE_ONLY_ID,
            ConnectionStrategyManager.directStrategyId(routeOnly = true, ipv6 = true),
        )
    }

    @Test
    fun relayProfilePreservesTlsAndTransportIdentityWithoutMutatingSource() {
        val source = ProfileItem.create(EConfigType.VLESS).apply {
            server = "edge.example.com"
            serverPort = "443"
            network = "ws"
            security = "tls"
            sni = ""
            host = ""
        }

        val relay = Zapret2FlowRelay.buildRelayProfile(source, 23456)

        assertEquals("edge.example.com", source.server)
        assertEquals("443", source.serverPort)
        assertEquals(AppConfig.LOOPBACK, relay.server)
        assertEquals("23456", relay.serverPort)
        assertEquals("edge.example.com", relay.sni)
        assertEquals("edge.example.com", relay.host)
    }

    @Test
    fun zapretStartScriptRetainsRootForRawPacketSend() {
        val strategy = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID))
        val script = Zapret2RuntimeManager.buildStartScript(
            binaryPath = "/data/app/libzapret2_nfqws.so",
            stagedLuaLib = "/data/user/0/app/files/zapret-lib.lua",
            stagedLuaAnti = "/data/user/0/app/files/zapret-antidpi.lua",
            runtimeDir = "/data/local/tmp/v2app-zapret2-test",
            runtimeLuaLib = "/data/local/tmp/v2app-zapret2-test/zapret-lib.lua",
            runtimeLuaAnti = "/data/local/tmp/v2app-zapret2-test/zapret-antidpi.lua",
            pidFile = "/data/local/tmp/v2app-zapret2-test/nfqws2.pid",
            logFile = "/data/local/tmp/v2app-zapret2-test/nfqws2.log",
            exitFile = "/data/user/0/app/files/zapret2-exit-test",
            targets = listOf("203.0.113.10"),
            port = 443,
            l7 = strategy.l7,
            strategyArgs = Zapret2ProfileManager.buildStrategyArguments(strategy),
            sourcePorts = listOf(43123),
        )

        assertTrue(script.contains("'--uid=0'"), "Android nfqws otherwise defaults to nobody and rawsend fails")
        assertFalse(script.contains("--uid=1"))
        assertTrue(script.contains("--qnum=300"))
        assertTrue(script.contains("nfqws-watch.sh"))
        assertTrue(script.contains("wait \"\$CHILD\""), "Exit monitoring must block on the owned nfqws child")
        assertFalse(
            script.contains("while kill -0 \"\$PID\" 2>/dev/null; do sleep 1; done"),
            "Active Zapret must not wake a root polling shell every second",
        )
    }

    @Test
    fun deviceProvenMultisplitIsFirstAndUsesExactNativeArguments() {
        val profile = Zapret2ProfileManager.getBuiltInProfiles().first()
        assertEquals(Zapret2ProfileManager.TLS_MULTISPLIT_ID, profile.id)
        assertTrue(Zapret2ProfileManager.validate(profile).success)
        assertEquals(
            listOf("--payload=tls_client_hello", "--lua-desync=multisplit:pos=1,midsld"),
            Zapret2ProfileManager.buildStrategyArguments(profile),
        )
    }

    @Test
    fun freshRootCapableTlsDefaultsToLowPowerZapretProfiles() {
        val profile = ProfileItem.create(EConfigType.VLESS).apply {
            server = "example.com"
            serverPort = "443"
            network = "ws"
            security = "tls"
        }

        assertEquals(
            Zapret2ProfileManager.TLS_MULTISPLIT_ID,
            ConnectionStrategyManager.defaultZapretStrategyId(
                profile = profile,
                hasPreference = false,
                rootAvailable = true,
            ),
        )

        val multidisorder = requireNotNull(
            Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_MULTIDISORDER_LOW_POWER_ID),
        )
        assertEquals(1, multidisorder.repeats)
        assertTrue(Zapret2ProfileManager.validate(multidisorder).success)
        assertEquals(
            listOf(
                "--payload=tls_client_hello",
                "--lua-desync=multidisorder:pos=2,midsld:ip_id=rnd",
            ),
            Zapret2ProfileManager.buildStrategyArguments(multidisorder),
        )

        assertEquals(
            260,
            requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID)).repeats,
        )
    }

    @Test
    fun injectedPacketsBypassRootCaptureBeforeAnyRouteMarkIsWritten() {
        listOf("iptables", "ip6tables").forEach { tool ->
            val script = RootProxyManager.buildMangleMarking(tool, 10294, false, false, emptyList())
            val bypass = "$tool -t mangle -A ${AppConfig.ROOT_IPTABLES_CHAIN} -m mark --mark 0x40000000/0x40000000 -j RETURN"
            assertTrue(script.contains(bypass))
            assertTrue(script.indexOf(bypass) < script.indexOf("-j MARK"))
        }
    }

    @Test
    fun nfqueueTestRuleIsScopedToOwnedSourcePortAndTarget() {
        val rules = Zapret2RuntimeManager.buildNfqueueRules(
            targets = listOf("203.0.113.10"),
            port = 443,
            sourcePorts = listOf(43123),
        )

        assertEquals(1, rules.size)
        val rule = rules.single()
        assertTrue(rule.contains("--sport 43123"))
        assertTrue(rule.contains("--dport 443"))
        assertTrue(rule.contains("203.0.113.10"))
        assertTrue(rule.contains("--queue-num 300"))
        assertTrue(rule.contains("--queue-bypass"))
        assertTrue(rule.contains("0x40000000"))
    }

    @Test
    fun historicalPassNeverCreatesLiveRoute() {
        ConnectionRouteState.clearLive()
        ConnectionRouteState.recordTest(
            ConnectionLabResult(
                nodeId = "node-a",
                strategyId = Zapret2ProfileManager.TLS_GENERIC_ID,
                status = ConnectionTestStatus.PASS,
                stage = "accepted",
            ),
        )

        assertFalse(ConnectionRouteState.isRouteRunning("node-a", Zapret2ProfileManager.TLS_GENERIC_ID))
        assertEquals(
            ConnectionTestStatus.PASS,
            ConnectionRouteState.lastTest("node-a", Zapret2ProfileManager.TLS_GENERIC_ID)?.status,
        )
    }
}
