package com.v2ray.ang.bypass

import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.util.JsonUtil

/**
 * Production Zapret2 strategy authority shared by live routing and Smart Test.
 *
 * The bounded built-ins are source-derived from the corrected Windows V2App Zapret2 authority.
 * Validation happens before any root shell or native nfqws2 execution.
 */
data class Zapret2ProfileDefinition(
    val id: String,
    val name: String,
    val payload: String,
    val l7: String,
    val positions: String,
    val repeats: Int,
    val ipId: String,
    val portMode: String = "node",
    val fixedPort: Int? = null,
    val addressFamily: String = "ipv4",
    val destinationScope: String = "node",
    val interfaceName: String = "",
    val luaDesync: List<String> = emptyList(),
)

data class Zapret2ProfileValidationResult(
    val success: Boolean,
    val message: String,
)

object Zapret2ProfileManager {
    private const val CUSTOM_KEY = "v2app.zapret2.custom.v1"
    const val TLS_GENERIC_ID = "builtin:zapret2:tls-generic:v1"
    const val TLS_WS_ID = "builtin:zapret2:tls-ws:v1"
    const val TLS_FAKE_R6_ID = "builtin:zapret2:tls-fake-r6:v1"
    const val TLS_FAKE_MD_ID = "builtin:zapret2:tls-fake-md:v1"
    const val TLS_MULTISPLIT_ID = "builtin:zapret2:tls-multisplit:v1"
    const val TLS_MULTIDISORDER_LOW_POWER_ID = "builtin:zapret2:tls-multidisorder-low-power:v3"

    private val tokenRegex = Regex("^[A-Za-z0-9_.-]+$")
    private val positionsRegex = Regex("^[A-Za-z0-9,+\\-]+$")
    private val luaDesyncRegex = Regex("^[A-Za-z0-9_.,+\\-=#:]+$")
    private val allowedLuaFunctions = setOf("tcpseg", "multisplit", "multidisorder", "fake", "drop")

    private val builtIns = listOf(
        Zapret2ProfileDefinition(
            id = TLS_MULTISPLIT_ID,
            name = "Zapret2 · multisplit 1,midsld",
            payload = "tls_client_hello",
            l7 = "tls",
            positions = "1,midsld",
            repeats = 1,
            ipId = "rnd",
            luaDesync = listOf("multisplit:pos=1,midsld"),
        ),
        Zapret2ProfileDefinition(
            id = TLS_MULTIDISORDER_LOW_POWER_ID,
            name = "Zapret2 · multidisorder 2,midsld · low power",
            payload = "tls_client_hello",
            l7 = "tls",
            positions = "2,midsld",
            repeats = 1,
            ipId = "rnd",
            luaDesync = listOf("multidisorder:pos=2,midsld:ip_id=rnd"),
        ),
        Zapret2ProfileDefinition(
            id = TLS_GENERIC_ID,
            name = "Zapret2 · legacy tcpseg r260 (generic)",
            payload = "tls_client_hello",
            l7 = "tls",
            positions = "0,midsld",
            repeats = 260,
            ipId = "rnd",
        ),
        Zapret2ProfileDefinition(
            id = TLS_WS_ID,
            name = "Zapret2 · legacy tcpseg pos 0,1 r260",
            payload = "tls_client_hello",
            l7 = "tls",
            positions = "0,1",
            repeats = 260,
            ipId = "rnd",
        ),
        Zapret2ProfileDefinition(
            id = TLS_FAKE_R6_ID,
            name = "Zapret2 · fake TLS badseq r6",
            payload = "tls_client_hello",
            l7 = "tls",
            positions = "0,midsld",
            repeats = 6,
            ipId = "rnd",
            // Keep the fake outside the server's receive window; an ordinary fake can
            // become real TLS input and break the connection on the physical device.
            luaDesync = listOf("fake:blob=fake_default_tls:tcp_seq=-10000:repeats=6"),
        ),
        Zapret2ProfileDefinition(
            id = TLS_FAKE_MD_ID,
            name = "Zapret2 · fake md5/seq + multidisorder",
            payload = "tls_client_hello",
            l7 = "tls",
            positions = "1,midsld",
            repeats = 1,
            ipId = "rnd",
            luaDesync = listOf(
                "fake:blob=fake_default_tls:tcp_md5:tcp_seq=-10000",
                "multidisorder:pos=1,midsld",
            ),
        ),
    )

    fun getBuiltInProfiles(): List<Zapret2ProfileDefinition> = builtIns.toList()

    fun getCustomProfiles(): List<Zapret2ProfileDefinition> = runCatching {
        val raw = MmkvManager.decodeSettingsString(CUSTOM_KEY).orEmpty()
        if (raw.isBlank()) emptyList() else
            JsonUtil.fromJson(raw, Array<Zapret2ProfileDefinition>::class.java).orEmpty()
                .filter { it.id.startsWith("custom:zapret2:") && validate(it).success }
                .distinctBy { it.id }
    }.getOrDefault(emptyList())

    fun getProfiles(): List<Zapret2ProfileDefinition> = builtIns + getCustomProfiles()

    @Synchronized
    fun saveCustom(profile: Zapret2ProfileDefinition): Zapret2ProfileValidationResult {
        val validation = validate(profile)
        if (!validation.success) return validation
        if (!profile.id.matches(Regex("^custom:zapret2:[A-Za-z0-9_-]{1,64}$"))) {
            return invalid("Custom profile identity is invalid.")
        }
        val profiles = getCustomProfiles().filterNot { it.id == profile.id } + profile
        if (profiles.size > 64) return invalid("At most 64 custom profiles are supported.")
        return if (MmkvManager.encodeSettings(CUSTOM_KEY, JsonUtil.toJson(profiles))) validation
        else invalid("Could not save profile.")
    }

    @Synchronized
    fun deleteCustom(id: String): Boolean = !isBuiltIn(id) &&
        MmkvManager.encodeSettings(CUSTOM_KEY, JsonUtil.toJson(getCustomProfiles().filterNot { it.id == id }))

    fun find(profileId: String): Zapret2ProfileDefinition? =
        builtIns.firstOrNull { it.id == profileId } ?: getCustomProfiles().firstOrNull { it.id == profileId }

    fun isBuiltIn(profileId: String): Boolean = builtIns.any { it.id == profileId }

    fun validate(profile: Zapret2ProfileDefinition): Zapret2ProfileValidationResult {
        if (profile.name.isBlank() || profile.name.trim().length > 80 ||
            profile.name.any { it.isISOControl() } || profile.name.contains("://")) {
            return invalid("Profile name is required and must be 80 characters or fewer.")
        }
        if (profile.payload.length > 64 || !tokenRegex.matches(profile.payload)) {
            return invalid("Payload must use a Zapret2 token.")
        }
        if (profile.l7 !in setOf("tls", "http", "quic")) {
            return invalid("L7 must use a Zapret2 token.")
        }
        if (profile.positions.length > 128 || !positionsRegex.matches(profile.positions)) {
            return invalid("Position expression is invalid.")
        }
        if (profile.repeats !in 1..1000) {
            return invalid("Repeats must be between 1 and 1000.")
        }
        if (profile.ipId !in setOf("rnd", "seq", "zero")) {
            return invalid("IP ID must be rnd, seq, or zero.")
        }
        if (profile.portMode !in setOf("node", "fixed")) {
            return invalid("Port mode must be node or fixed.")
        }
        if (profile.portMode == "fixed" && (profile.fixedPort == null || profile.fixedPort !in 1..65535)) {
            return invalid("Fixed port must be between 1 and 65535.")
        }
        if (profile.addressFamily !in setOf("ipv4", "ipv6", "dual")) {
            return invalid("Address family must be ipv4, ipv6, or dual.")
        }
        if (profile.destinationScope != "node") {
            return invalid("Android profiles must be scoped to the node.")
        }
        if (profile.interfaceName.isNotEmpty()) {
            return invalid("Interface overrides are not supported on Android.")
        }
        if (profile.luaDesync.size > 8) return invalid("Too many Lua desync expressions.")
        profile.luaDesync.forEach { expression ->
            if (expression.length > 512 || !luaDesyncRegex.matches(expression)) {
                return invalid("Invalid Zapret2 Lua desync expression.")
            }
            val function = expression.substringBefore(':')
            if (function !in allowedLuaFunctions) {
                return invalid("Unsupported Zapret2 Lua function: $function")
            }
            val options = expression.split(':').drop(1)
            if (options.any { option ->
                    val key = option.substringBefore('=')
                    val value = option.substringAfter('=', "")
                    when (key) {
                        "pos" -> value.isBlank() || value.length > 128 || !positionsRegex.matches(value)
                        "ip_id" -> value !in setOf("rnd", "seq", "zero")
                        "repeats" -> value.toIntOrNull() !in 1..1000
                        "blob" -> function != "fake" || value != "fake_default_tls"
                        "tcp_md5" -> function != "fake" || option != "tcp_md5"
                        "tcp_seq" -> function != "fake" ||
                            value.toIntOrNull()?.let { it in -2_000_000..2_000_000 } != true
                        else -> true
                    }
                } || options.map { it.substringBefore('=') }.distinct().size != options.size) {
                return invalid("Unsupported or invalid Lua desync option.")
            }
        }
        return Zapret2ProfileValidationResult(true, "OK")
    }

    fun buildStrategyArguments(profile: Zapret2ProfileDefinition): List<String> {
        val validation = validate(profile)
        require(validation.success) { validation.message }

        val desync = if (profile.luaDesync.isNotEmpty()) {
            profile.luaDesync
        } else {
            listOf("tcpseg:pos=${profile.positions}:ip_id=${profile.ipId}:repeats=${profile.repeats}")
        }
        return buildList {
            add("--payload=${profile.payload}")
            desync.forEach { add("--lua-desync=$it") }
        }
    }

    fun validateOwnedSourcePorts(sourcePorts: Collection<Int>, required: Boolean): Zapret2ProfileValidationResult {
        val normalized = sourcePorts.distinct().sorted()
        if (normalized.any { it !in 1..65535 }) {
            return invalid("Invalid Zapret2 source-port identity.")
        }
        if (required && normalized.isEmpty()) {
            return invalid("Zapret2 test sessions require at least one owned source port.")
        }
        return Zapret2ProfileValidationResult(true, "OK")
    }

    private fun invalid(message: String) = Zapret2ProfileValidationResult(false, message)
}
