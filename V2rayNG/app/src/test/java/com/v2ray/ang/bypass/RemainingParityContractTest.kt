package com.v2ray.ang.bypass

import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import org.junit.jupiter.api.Assertions.*
import org.junit.jupiter.api.Test

class RemainingParityContractTest {
    @Test fun automaticZapretDefaultRequiresRootAndPreservesExplicitChoices() {
        assertEquals(Zapret2ProfileManager.TLS_MULTISPLIT_ID,
            ConnectionStrategyManager.defaultZapretStrategyId(node(), false, true))
        assertNull(ConnectionStrategyManager.defaultZapretStrategyId(node(), false, false))
        assertNull(ConnectionStrategyManager.defaultZapretStrategyId(node(), true, true))
        assertNull(ConnectionStrategyManager.defaultZapretStrategyId(node().copy(configType = EConfigType.SLIPNET), false, true))
        assertNull(ConnectionStrategyManager.defaultZapretStrategyId(node().copy(security = ""), false, true))
    }

    private fun node() = ProfileItem.create(EConfigType.VLESS).apply {
        server = "edge.example.com"; serverPort = "443"; network = "ws"; security = "tls"
        host = "front.example.com"; sni = "tls.example.com"; path = "/ws"; password = "secret"
    }

    @Test fun domainTargetsRespectTransportAndRealityAuthority() {
        assertEquals(
            listOf(DomainCandidateField.SNI, DomainCandidateField.HOST, DomainCandidateField.DIAL_MODE),
            DomainCandidateResolver.targets(node()),
        )
        assertEquals(
            listOf(DomainCandidateField.HOST, DomainCandidateField.DIAL_MODE),
            DomainCandidateResolver.targets(node().copy(security = "reality")),
        )
        assertEquals(
            listOf(DomainCandidateField.SNI, DomainCandidateField.GRPC_AUTHORITY, DomainCandidateField.DIAL_MODE),
            DomainCandidateResolver.targets(node().copy(network = "grpc")),
        )
        assertTrue(DomainCandidateResolver.targets(node().copy(configType = EConfigType.SLIPNET)).isEmpty())
        assertTrue(DomainCandidateResolver.targets(node().copy(configType = EConfigType.CUSTOM)).isEmpty())
        assertTrue(DomainCandidateResolver.targets(node().copy(network = "kcp", security = "")).isEmpty())
    }

    @Test fun candidateValidationRejectsUrisAddressesAndInjection() {
        assertEquals("front.example.com", DomainCandidateResolver.normalize(" FRONT.Example.com. "))
        listOf("", "https://example.com", "1.2.3.4", "::1", "user@example.com", "bad host.com", "-bad.example.com", "example.com;reboot", "a..com")
            .forEach { assertNull(DomainCandidateResolver.normalize(it), it) }
    }

    @Test fun candidatesChangeOnlyTheSupportedHostnameField() {
        val original = node()
        assertEquals(original.copy(host = "new.example.com"), DomainCandidateResolver.candidateCopy(original, DomainCandidateField.HOST, "NEW.example.com"))
        assertEquals("front.example.com", original.host)
        assertThrows(IllegalArgumentException::class.java) {
            DomainCandidateResolver.candidateCopy(original.copy(security = "reality"), DomainCandidateField.SNI, "new.example.com")
        }
        assertThrows(IllegalArgumentException::class.java) { DomainCandidateResolver.candidateCopy(original, DomainCandidateField.HOST, "bad host") }
    }

    @Test fun runtimePolicySurvivesRenamingButNotFunctionalChanges() {
        val original = node()
        val identity = PrivateDefaultRuntimePolicy.functionalIdentity(original)
        val policies = mapOf(identity to 2048)
        assertEquals(2048, PrivateDefaultRuntimePolicy.wsEarlyData(original.copy(remarks = "renamed", addedTime = 4, subscriptionId = "other"), policies))
        assertEquals(0, PrivateDefaultRuntimePolicy.wsEarlyData(original.copy(path = "/changed"), policies))
        assertEquals(0, PrivateDefaultRuntimePolicy.wsEarlyData(original.copy(password = "changed"), policies))
        assertEquals(0, PrivateDefaultRuntimePolicy.wsEarlyData(original.copy(network = "grpc"), policies))
        assertEquals(0, PrivateDefaultRuntimePolicy.wsEarlyData(original.copy(remarks = "03-cdn-ws-domain"), emptyMap()))
        assertFalse(identity.contains("secret"))
    }

    @Test fun earlyDataUsesPinnedXrayPathContractWithoutChangingOtherParameters() {
        assertEquals("/ws?ed=2048", PrivateDefaultRuntimePolicy.wsPathWithEarlyData("/ws", 2048))
        assertEquals("/?ed=2560", PrivateDefaultRuntimePolicy.wsPathWithEarlyData(null, 2560))
        assertEquals("/ws?token=a%2Fb&ed=2560#fragment",
            PrivateDefaultRuntimePolicy.wsPathWithEarlyData("/ws?ed=1&token=a%2Fb&%65d=2#fragment", 2560))
    }

    @Test fun staleRollbackCannotOverwriteNewStopOrSelection() {
        val guard = RouteSwitchGuard()
        val first = guard.begin()
        assertTrue(guard.mayRestore(first, "candidate", "candidate"))
        assertFalse(guard.mayRestore(first, "candidate", "new-user-selection"))
        guard.invalidate()
        assertFalse(guard.mayRestore(first, "candidate", "candidate"))
        val second = guard.begin()
        assertFalse(guard.owns(first))
        assertTrue(guard.owns(second))
        guard.begin()
        assertFalse(guard.owns(second))
    }

    @Test fun acceptedPublicationAndStopShareOneOwnershipBoundary() {
        val guard = RouteSwitchGuard()
        val token = guard.begin()
        var published = false
        guard.invalidate()
        assertFalse(guard.publishIfOwned(token) { published = true })
        assertFalse(published)
        val current = guard.begin()
        assertTrue(guard.publishIfOwned(current) { published = true })
        assertTrue(published)
    }

    @Test fun customDefinitionsUseSameStrictNativePolicyAsBuiltIns() {
        val profile = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID)).copy(id = "custom:zapret2:test", name = "Custom")
        assertTrue(Zapret2ProfileManager.validate(profile).success)
        assertFalse(Zapret2ProfileManager.isBuiltIn(profile.id))
        assertEquals(Zapret2ProfileManager.buildStrategyArguments(profile), Zapret2ProfileManager.buildStrategyArguments(profile.copy(name = "Renamed")))

        val fakeR6 = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_FAKE_R6_ID))
        assertTrue(Zapret2ProfileManager.validate(fakeR6).success)
        assertEquals(
            listOf("--payload=tls_client_hello", "--lua-desync=fake:blob=fake_default_tls:tcp_seq=-10000:repeats=6"),
            Zapret2ProfileManager.buildStrategyArguments(fakeR6),
        )
        val fakeMd = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_FAKE_MD_ID))
        assertTrue(Zapret2ProfileManager.validate(fakeMd).success)
        assertEquals(
            listOf(
                "--payload=tls_client_hello",
                "--lua-desync=fake:blob=fake_default_tls:tcp_md5:tcp_seq=-10000",
                "--lua-desync=multidisorder:pos=1,midsld",
            ),
            Zapret2ProfileManager.buildStrategyArguments(fakeMd),
        )

        listOf(
            "tcpseg:cmd=reboot",
            "tcpseg:repeats=1001",
            "tcpseg:ip_id=bad",
            "tcpseg:pos=0:pos=1",
            "os_execute:cmd=x",
            "tcpseg:pos=0;reboot",
            "fake:blob=other_tls:repeats=6",
            "tcpseg:tcp_md5",
            "fake:tcp_md5=1",
            "fake:tcp_seq=3000000",
        ).forEach { assertFalse(Zapret2ProfileManager.validate(profile.copy(luaDesync = listOf(it))).success, it) }
        assertFalse(Zapret2ProfileManager.validate(profile.copy(destinationScope = "all")).success)
        assertFalse(Zapret2ProfileManager.validate(profile.copy(interfaceName = "eth0;reboot")).success)
        assertFalse(Zapret2ProfileManager.validate(profile.copy(name = "slipnet://secret")).success)
    }

    @Test fun profilePresentationMasksOpaqueUrisAcrossLabAndStatus() {
        assertEquals("SlipNet", ProfilePresentation.name(node().copy(configType = EConfigType.SLIPNET, server = "slipnet-enc://secret", remarks = "secret")))
        assertEquals("VLESS", ProfilePresentation.name(node().copy(remarks = "slipnet://secret")))
        assertEquals("Renamed", ProfilePresentation.name(node().copy(remarks = "Renamed")))
    }
}
