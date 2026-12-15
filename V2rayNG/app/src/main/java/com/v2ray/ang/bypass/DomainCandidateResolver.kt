package com.v2ray.ang.bypass

import android.content.Context
import com.v2ray.ang.core.CoreConfigManager
import com.v2ray.ang.core.CoreNativeManager
import com.v2ray.ang.core.CoreOutboundBuilder
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.handler.SettingsManager
import com.v2ray.ang.util.JsonUtil
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import java.net.IDN

enum class DomainCandidateField { SNI, HOST, GRPC_AUTHORITY, DIAL_MODE }

data class DomainCapabilityPlan(
    val field: DomainCandidateField,
    val mutable: Boolean,
    val currentValue: String?,
    val providerId: String?,
    val providerLabel: String?,
    val providerEvidence: String?,
    val automaticDiscovery: Boolean,
    val reason: String,
)

data class DomainCandidateDiscovery(
    val capability: DomainCapabilityPlan,
    val candidates: List<String>,
    val manualCount: Int,
    val automaticCount: Int,
    val sourceSummary: String,
)

data class DomainCandidateResult(
    val nodeId: String,
    val identity: String,
    val field: DomainCandidateField,
    val candidate: String,
    val status: ConnectionTestStatus,
    val elapsedMillis: Long,
    val fullVerified: Boolean,
)

object DomainCandidateResolver {
    private const val CACHE_KEY = "v2app.domain.results.v1"
    private const val MAX_CANDIDATES = 32
    private const val DECOY_PREFIX = "Decoy222.auto."

    fun targets(node: ProfileItem): List<DomainCandidateField> = buildList {
        if (node.configType in setOf(EConfigType.SLIPNET, EConfigType.CUSTOM)) return@buildList
        if (node.security.equals("tls", true)) add(DomainCandidateField.SNI)
        val network = node.network?.trim()?.lowercase()
        if (network in setOf("ws", "http", "httpupgrade", "xhttp") ||
            (network in setOf("tcp", "raw") && node.headerType.equals("http", true))
        ) {
            add(DomainCandidateField.HOST)
        }
        if (network == "grpc") add(DomainCandidateField.GRPC_AUTHORITY)
        if (CoreOutboundBuilder.supportsProfileDialMode(node)) add(DomainCandidateField.DIAL_MODE)
    }

    fun normalize(candidate: String): String? = runCatching {
        val value = IDN.toASCII(candidate.trim().trimEnd('.')).lowercase()
        require(value.length in 1..253 && value.contains('.') && !value.matches(Regex("[0-9.]+")))
        require(value.split('.').all {
            it.length in 1..63 && it.matches(Regex("[a-z0-9](?:[a-z0-9-]*[a-z0-9])?"))
        })
        value
    }.getOrNull()

    fun normalizeList(raw: String): List<String> = raw
        .split(Regex("[\\s,;]+"))
        .mapNotNull(::normalize)
        .distinct()
        .take(MAX_CANDIDATES)

    fun candidateCopy(node: ProfileItem, field: DomainCandidateField, candidate: String): ProfileItem {
        require(field in targets(node)) { "Unsupported hostname field" }
        val hostname = requireNotNull(normalize(candidate)) { "Candidate must be a hostname" }
        return when (field) {
            DomainCandidateField.SNI -> node.copy(sni = hostname)
            DomainCandidateField.HOST -> node.copy(host = hostname)
            DomainCandidateField.GRPC_AUTHORITY -> node.copy(authority = hostname)
            DomainCandidateField.DIAL_MODE -> node.copy(dialMode = DECOY_PREFIX + hostname)
        }
    }

    fun capabilityPlan(context: Context, node: ProfileItem, field: DomainCandidateField): DomainCapabilityPlan {
        require(field in targets(node)) { "Unsupported hostname field" }
        val provider = DomainProviderRegistry.classifyNode(context, node)
        val current = currentCandidate(node, field)
        val network = node.network?.trim()?.lowercase().orEmpty()
        val reason = when (field) {
            DomainCandidateField.SNI ->
                "TLS SNI only. Certificate validation and endpoint routing still have to pass the full profile."
            DomainCandidateField.HOST ->
                "Transport Host for $network. Real server and TLS SNI are not changed by this test."
            DomainCandidateField.GRPC_AUTHORITY ->
                "gRPC authority only. Real server and TLS SNI remain profile-owned."
            DomainCandidateField.DIAL_MODE ->
                "Decoy222 first-dial hint only. Real server, TLS SNI, Host and gRPC authority remain unchanged."
        }
        return DomainCapabilityPlan(
            field = field,
            mutable = true,
            currentValue = current,
            providerId = provider?.id,
            providerLabel = provider?.label,
            providerEvidence = provider?.evidence,
            automaticDiscovery = provider != null,
            reason = reason,
        )
    }

    fun results(): List<DomainCandidateResult> = runCatching {
        val raw = MmkvManager.decodeSettingsString(CACHE_KEY).orEmpty()
        if (raw.isBlank()) emptyList()
        else JsonUtil.fromJson(raw, Array<DomainCandidateResult>::class.java).orEmpty().toList()
    }.getOrDefault(emptyList())

    /**
     * Local-only plan used by passive UI refresh. It never performs network discovery.
     * Automatic provider discovery is explicit through discover().
     */
    fun plan(
        context: Context,
        nodeId: String,
        node: ProfileItem,
        field: DomainCandidateField,
        manual: String = "",
    ): List<String> {
        require(field in targets(node))
        val identity = PrivateDefaultRuntimePolicy.functionalIdentity(node)
        val cached = results().filter {
            it.nodeId == nodeId &&
                it.identity == identity &&
                it.field == field &&
                it.fullVerified &&
                it.status == ConnectionTestStatus.PASS
        }.map { it.candidate }
        return (cached + listOfNotNull(currentCandidate(node, field)) + normalizeList(manual))
            .mapNotNull(::normalize)
            .distinct()
            .take(MAX_CANDIDATES)
    }

    fun discover(
        context: Context,
        nodeId: String,
        node: ProfileItem,
        field: DomainCandidateField,
        manualRaw: String,
        includeAutomatic: Boolean = true,
    ): DomainCandidateDiscovery {
        val capability = capabilityPlan(context, node, field)
        val identity = PrivateDefaultRuntimePolicy.functionalIdentity(node)
        val manual = normalizeList(manualRaw)
        val cached = results().filter {
            it.nodeId == nodeId &&
                it.identity == identity &&
                it.field == field &&
                it.fullVerified &&
                it.status == ConnectionTestStatus.PASS
        }.map { it.candidate }
        val current = listOfNotNull(currentCandidate(node, field))
        val automatic = if (includeAutomatic && capability.automaticDiscovery) {
            DomainProviderRegistry.loadProviderDomains(
                context,
                requireNotNull(capability.providerId),
                allowNetwork = true,
            )
        } else {
            DomainProviderDomainLoad(emptyList(), "", false)
        }

        val candidates = (cached + current + manual + automatic.domains)
            .mapNotNull(::normalize)
            .distinct()
            .take(MAX_CANDIDATES)

        val sourceSummary = when {
            includeAutomatic && capability.providerId == null ->
                "Automatic discovery skipped: endpoint provider could not be identified; using manual/current/verified candidates only."
            automatic.domains.isNotEmpty() ->
                "${capability.providerLabel}: ${automatic.source}"
            includeAutomatic ->
                "No automatic provider candidates were available."
            else ->
                "Automatic provider discovery disabled; using manual/current/verified candidates only."
        }

        return DomainCandidateDiscovery(
            capability = capability,
            candidates = candidates,
            manualCount = manual.size,
            automaticCount = automatic.domains.size,
            sourceSummary = sourceSummary,
        )
    }

    /** Isolated full-profile measurement never rewrites the selected profile or touches live routing. */
    suspend fun verify(
        context: Context,
        nodeId: String,
        fieldName: String,
        candidate: String,
    ): ConnectionLabResult {
        val started = System.currentTimeMillis()
        val strategy = "domain:$fieldName:${normalize(candidate).orEmpty()}"
        val node = MmkvManager.decodeServerConfig(nodeId)
            ?: return ConnectionLabResult(nodeId, strategy, ConnectionTestStatus.FAIL, "prepare")
        if (ConnectionRouteState.currentRoute()?.requiresZapret2 == true) {
            return ConnectionLabResult(
                nodeId,
                strategy,
                ConnectionTestStatus.ISOLATION_LIMITATION,
                "isolation",
                "A live packet-filter route cannot be isolated from this hostname probe.",
            )
        }
        val field = DomainCandidateField.valueOf(fieldName)
        val copy = candidateCopy(node, field, candidate)
        currentCoroutineContext().ensureActive()
        val config = CoreConfigManager.getV2rayConfig4Speedtest(context, nodeId, copy)
        val delay = if (config.status) {
            CoreNativeManager.measureOutboundDelay(config.content, SettingsManager.getDelayTestUrl())
        } else {
            -1L
        }
        currentCoroutineContext().ensureActive()
        val status = if (delay >= 0) ConnectionTestStatus.PASS else ConnectionTestStatus.FAIL
        val result = DomainCandidateResult(
            nodeId,
            PrivateDefaultRuntimePolicy.functionalIdentity(node),
            field,
            requireNotNull(normalize(candidate)),
            status,
            System.currentTimeMillis() - started,
            delay >= 0,
        )
        val retained = results().filterNot {
            it.nodeId == nodeId && it.field == field && it.candidate == result.candidate
        }
        check(MmkvManager.encodeSettings(CACHE_KEY, JsonUtil.toJson((retained + result).takeLast(256))))
        return ConnectionLabResult(
            nodeId,
            strategy,
            status,
            if (delay >= 0) "accepted" else "egress",
            evidence = if (delay >= 0) "egress_delay_ms=$delay" else "Isolated egress did not pass",
            elapsedMillis = result.elapsedMillis,
        )
    }

    fun apply(nodeId: String, field: DomainCandidateField, candidate: String): Boolean {
        val node = MmkvManager.decodeServerConfig(nodeId) ?: return false
        val identity = PrivateDefaultRuntimePolicy.functionalIdentity(node)
        val normalized = normalize(candidate) ?: return false
        if (results().none {
                it.nodeId == nodeId &&
                    it.identity == identity &&
                    it.field == field &&
                    it.candidate == normalized &&
                    it.status == ConnectionTestStatus.PASS &&
                    it.fullVerified
            }
        ) {
            return false
        }
        MmkvManager.encodeServerConfig(nodeId, candidateCopy(node, field, normalized))
        return true
    }

    private fun currentCandidate(node: ProfileItem, field: DomainCandidateField): String? = when (field) {
        DomainCandidateField.SNI -> normalize(node.sni.orEmpty())
        DomainCandidateField.HOST -> normalize(node.host.orEmpty())
        DomainCandidateField.GRPC_AUTHORITY -> normalize(node.authority.orEmpty())
        DomainCandidateField.DIAL_MODE -> node.dialMode
            ?.takeIf { it.startsWith(DECOY_PREFIX, ignoreCase = true) }
            ?.drop(DECOY_PREFIX.length)
            ?.let(::normalize)
    }
}
