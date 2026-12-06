package com.v2ray.ang.bypass

import android.content.Context
import com.v2ray.ang.core.CoreConfigManager
import com.v2ray.ang.core.CoreNativeManager
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.handler.SettingsManager
import com.v2ray.ang.util.JsonUtil
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import java.net.IDN

/** Same supported fields as corrected Windows; REALITY SNI remains node-native. */
enum class DomainCandidateField { SNI, HOST, GRPC_AUTHORITY }
data class DomainCatalogEntry(val domain: String, val tags: List<String>, val priority: Int = 100, val source: String = "bundled")
data class DomainCatalog(val schema: String, val candidates: List<DomainCatalogEntry>)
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

    fun targets(node: ProfileItem): List<DomainCandidateField> = buildList {
        if (node.configType in setOf(EConfigType.SLIPNET, EConfigType.CUSTOM)) return@buildList
        if (node.security.equals("tls", true)) add(DomainCandidateField.SNI)
        val network = node.network?.lowercase()
        if (network in setOf("ws", "httpupgrade", "xhttp") ||
            (network in setOf("tcp", "raw") && node.headerType.equals("http", true))) add(DomainCandidateField.HOST)
        if (network == "grpc") add(DomainCandidateField.GRPC_AUTHORITY)
    }

    fun normalize(candidate: String): String? = runCatching {
        val value = IDN.toASCII(candidate.trim().trimEnd('.')).lowercase()
        require(value.length in 1..253 && value.contains('.') && !value.matches(Regex("[0-9.]+")))
        require(value.split('.').all { it.length in 1..63 && it.matches(Regex("[a-z0-9](?:[a-z0-9-]*[a-z0-9])?")) })
        value
    }.getOrNull()

    fun candidateCopy(node: ProfileItem, field: DomainCandidateField, candidate: String): ProfileItem {
        require(field in targets(node)) { "Unsupported hostname field" }
        val hostname = requireNotNull(normalize(candidate)) { "Candidate must be a hostname" }
        return when (field) {
            DomainCandidateField.SNI -> node.copy(sni = hostname)
            DomainCandidateField.HOST -> node.copy(host = hostname)
            DomainCandidateField.GRPC_AUTHORITY -> node.copy(authority = hostname)
        }
    }

    fun results(): List<DomainCandidateResult> = runCatching {
        val raw = MmkvManager.decodeSettingsString(CACHE_KEY).orEmpty()
        if (raw.isBlank()) emptyList() else JsonUtil.fromJson(raw, Array<DomainCandidateResult>::class.java).orEmpty().toList()
    }.getOrDefault(emptyList())

    fun plan(context: Context, nodeId: String, node: ProfileItem, field: DomainCandidateField, manual: String = ""): List<String> {
        require(field in targets(node))
        if (manual.isNotBlank()) requireNotNull(normalize(manual)) { "Candidate must be a hostname" }
        val current = when (field) {
            DomainCandidateField.SNI -> node.sni
            DomainCandidateField.HOST -> node.host
            DomainCandidateField.GRPC_AUTHORITY -> node.authority
        }
        val catalog = context.assets.open("domain-candidates.json").bufferedReader().use { reader ->
            requireNotNull(JsonUtil.fromJson(reader.readText(), DomainCatalog::class.java))
        }
        require(catalog.schema == "v2app.domain-candidates/v1")
        val cached = results().filter { it.field == field && it.fullVerified && it.status == ConnectionTestStatus.PASS }
        val identity = PrivateDefaultRuntimePolicy.functionalIdentity(node)
        return (cached.filter { it.nodeId == nodeId && it.identity == identity }.map { it.candidate } +
            listOfNotNull(current) + listOf(manual) + catalog.candidates.sortedBy { it.priority }.map { it.domain })
            .mapNotNull(::normalize).distinct().take(32)
    }

    /** Isolated core measurement never rewrites the selected profile or touches live routing. */
    suspend fun verify(context: Context, nodeId: String, fieldName: String, candidate: String): ConnectionLabResult {
        val started = System.currentTimeMillis()
        val strategy = "domain:$fieldName:${normalize(candidate).orEmpty()}"
        val node = MmkvManager.decodeServerConfig(nodeId)
            ?: return ConnectionLabResult(nodeId, strategy, ConnectionTestStatus.FAIL, "prepare")
        if (ConnectionRouteState.currentRoute()?.requiresZapret2 == true) {
            return ConnectionLabResult(nodeId, strategy, ConnectionTestStatus.ISOLATION_LIMITATION, "isolation",
                "A live packet-filter route cannot be isolated from this hostname probe.")
        }
        val field = DomainCandidateField.valueOf(fieldName)
        val copy = candidateCopy(node, field, candidate)
        currentCoroutineContext().ensureActive()
        val config = CoreConfigManager.getV2rayConfig4Speedtest(context, nodeId, copy)
        val delay = if (config.status) CoreNativeManager.measureOutboundDelay(config.content, SettingsManager.getDelayTestUrl()) else -1L
        currentCoroutineContext().ensureActive()
        val status = if (delay >= 0) ConnectionTestStatus.PASS else ConnectionTestStatus.FAIL
        val result = DomainCandidateResult(nodeId, PrivateDefaultRuntimePolicy.functionalIdentity(node), field,
            requireNotNull(normalize(candidate)), status, System.currentTimeMillis() - started, delay >= 0)
        val retained = results().filterNot { it.nodeId == nodeId && it.field == field && it.candidate == result.candidate }
        check(MmkvManager.encodeSettings(CACHE_KEY, JsonUtil.toJson((retained + result).takeLast(256))))
        return ConnectionLabResult(nodeId, strategy, status, if (delay >= 0) "accepted" else "egress",
            evidence = if (delay >= 0) "egress_delay_ms=$delay" else "Isolated egress did not pass", elapsedMillis = result.elapsedMillis)
    }

    fun apply(nodeId: String, field: DomainCandidateField, candidate: String): Boolean {
        val node = MmkvManager.decodeServerConfig(nodeId) ?: return false
        val identity = PrivateDefaultRuntimePolicy.functionalIdentity(node)
        val normalized = normalize(candidate) ?: return false
        if (results().none { it.nodeId == nodeId && it.identity == identity && it.field == field &&
                it.candidate == normalized && it.status == ConnectionTestStatus.PASS && it.fullVerified }) return false
        MmkvManager.encodeServerConfig(nodeId, candidateCopy(node, field, normalized))
        return true
    }
}
