package com.v2ray.ang.bypass

import android.content.Context
import com.v2ray.ang.dto.UrlContentRequest
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.util.HttpUtil
import com.v2ray.ang.util.JsonUtil
import java.io.File
import java.net.InetAddress

data class DomainProviderSourceRef(
    val repository: String = "",
    val commit: String = "",
    val path: String? = null,
    val pathTemplate: String? = null,
)

data class DomainProviderDefinition(
    val id: String,
    val label: String,
    val cidrs: List<String> = emptyList(),
    val feedUrl: String = "",
    val fallbackSeeds: List<String> = emptyList(),
)

data class DomainProviderCatalog(
    val schema: String,
    val cidrSource: DomainProviderSourceRef,
    val domainSource: DomainProviderSourceRef,
    val fingerprintSource: DomainProviderSourceRef,
    val providers: List<DomainProviderDefinition>,
)

data class DomainProviderMatch(
    val id: String,
    val label: String,
    val evidence: String,
)

data class DomainProviderDomainLoad(
    val domains: List<String>,
    val source: String,
    val remote: Boolean,
)

object DomainProviderRegistry {
    private const val SCHEMA = "v2app.domain-provider/v1"
    private const val MAX_FEED_BYTES = 128 * 1024
    private const val MAX_PARSED_DOMAINS = 128
    private const val HTTP_TIMEOUT_MS = 8_000

    @Volatile
    private var catalogCache: DomainProviderCatalog? = null

    fun catalog(context: Context): DomainProviderCatalog {
        catalogCache?.let { return it }
        return synchronized(this) {
            catalogCache ?: context.assets.open("domain-provider-catalog.json").bufferedReader().use { reader ->
                requireNotNull(JsonUtil.fromJson(reader.readText(), DomainProviderCatalog::class.java)).also {
                    require(it.schema == SCHEMA)
                    catalogCache = it
                }
            }
        }
    }

    fun classifyNode(context: Context, node: ProfileItem): DomainProviderMatch? {
        val anchors = listOf(node.server, node.sni, node.host, node.authority)
            .mapNotNull { it?.trim()?.trim('[', ']')?.takeIf(String::isNotBlank) }
            .distinct()
        val matches = anchors.mapNotNull { classifyHost(context, it) }
        val providerIds = matches.map { it.id }.distinct()
        if (providerIds.size != 1) return null
        val first = matches.first()
        return first.copy(evidence = matches.joinToString("; ") { it.evidence })
    }

    fun classifyHost(context: Context, host: String): DomainProviderMatch? = runCatching {
        val providers = catalog(context).providers
        val addresses = InetAddress.getAllByName(host.trim().trim('[', ']')).toList()
        val matched = providers.filter { provider ->
            addresses.any { address -> provider.cidrs.any { cidr -> ipInCidr(address.hostAddress.orEmpty(), cidr) } }
        }
        if (matched.size != 1) return@runCatching null
        val provider = matched.single()
        val ip = addresses.firstOrNull { address ->
            provider.cidrs.any { cidr -> ipInCidr(address.hostAddress.orEmpty(), cidr) }
        }?.hostAddress.orEmpty()
        DomainProviderMatch(provider.id, provider.label, "$host -> $ip")
    }.getOrNull()

    fun loadProviderDomains(context: Context, providerId: String, allowNetwork: Boolean): DomainProviderDomainLoad {
        val catalog = catalog(context)
        val provider = catalog.providers.firstOrNull { it.id == providerId }
            ?: return DomainProviderDomainLoad(emptyList(), "provider unavailable", false)
        val cacheDir = File(context.cacheDir, "domain-provider-feeds").apply { mkdirs() }
        val cacheFile = File(cacheDir, "${provider.id}-${catalog.domainSource.commit.take(12)}.txt")
        val cached = cacheFile.takeIf(File::isFile)?.readText()?.let(::parseProviderFeed).orEmpty()
        if (cached.isNotEmpty()) {
            return DomainProviderDomainLoad(
                cached,
                "v2fly/domain-list-community@${catalog.domainSource.commit.take(12)} cache",
                false,
            )
        }

        if (allowNetwork && provider.feedUrl.isNotBlank()) {
            val body = HttpUtil.getUrlContent(UrlContentRequest(provider.feedUrl, timeout = HTTP_TIMEOUT_MS))
            if (!body.isNullOrBlank() && body.length <= MAX_FEED_BYTES) {
                val parsed = parseProviderFeed(body)
                if (parsed.isNotEmpty()) {
                    runCatching { cacheFile.writeText(parsed.joinToString("\n", postfix = "\n")) }
                    return DomainProviderDomainLoad(
                        parsed,
                        "v2fly/domain-list-community@${catalog.domainSource.commit.take(12)}",
                        true,
                    )
                }
            }
        }

        return DomainProviderDomainLoad(
            provider.fallbackSeeds.mapNotNull(DomainCandidateResolver::normalize).distinct(),
            "ProjectDiscovery/cdncheck@${catalog.fingerprintSource.commit.take(12)} fallback",
            false,
        )
    }

    internal fun parseProviderFeed(raw: String): List<String> = raw.lineSequence()
        .map { it.substringBefore('#').trim() }
        .filter { it.isNotBlank() }
        .map { it.substringBefore(' ').trim() }
        .filterNot {
            it.startsWith("include:", true) ||
                it.startsWith("regexp:", true) ||
                it.startsWith("keyword:", true)
        }
        .map { value ->
            when {
                value.startsWith("domain:", true) -> value.substringAfter(':')
                value.startsWith("full:", true) -> value.substringAfter(':')
                else -> value
            }
        }
        .mapNotNull(DomainCandidateResolver::normalize)
        .distinct()
        .take(MAX_PARSED_DOMAINS)
        .toList()

    internal fun ipInCidr(ip: String, cidr: String): Boolean = runCatching {
        val parts = cidr.split('/')
        if (parts.size != 2) return@runCatching false
        val address = InetAddress.getByName(ip).address
        val network = InetAddress.getByName(parts[0]).address
        if (address.size != network.size) return@runCatching false
        val prefix = parts[1].toInt()
        if (prefix !in 0..(address.size * 8)) return@runCatching false
        val wholeBytes = prefix / 8
        val remainingBits = prefix % 8
        for (index in 0 until wholeBytes) {
            if (address[index] != network[index]) return@runCatching false
        }
        if (remainingBits == 0) return@runCatching true
        val mask = (0xff shl (8 - remainingBits)) and 0xff
        (address[wholeBytes].toInt() and mask) == (network[wholeBytes].toInt() and mask)
    }.getOrDefault(false)
}
