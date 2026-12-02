package com.v2ray.ang.bypass

/**
 * Production Zapret2 strategy authority shared by live routing and Smart Test.
 *
 * The two built-ins intentionally match the corrected Windows V2App contract.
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
    const val TLS_GENERIC_ID = "builtin:zapret2:tls-generic:v1"
    const val TLS_WS_ID = "builtin:zapret2:tls-ws:v1"

    private val tokenRegex = Regex("^[A-Za-z0-9_.-]+$")
    private val positionsRegex = Regex("^[A-Za-z0-9,+\\-]+$")
    private val luaDesyncRegex = Regex("^[A-Za-z0-9_.,+\\-=#:]+$")
    private val allowedLuaFunctions = setOf("tcpseg", "multisplit", "multidisorder", "fake", "drop")

    private val builtIns = listOf(
        Zapret2ProfileDefinition(
            id = TLS_GENERIC_ID,
            name = "Zapret2 · tcpseg r260 (generic)",
            payload = "tls_client_hello",
            l7 = "tls",
            positions = "0,midsld",
            repeats = 260,
            ipId = "rnd",
        ),
        Zapret2ProfileDefinition(
            id = TLS_WS_ID,
            name = "Zapret2 · tcpseg pos 0,1 r260",
            payload = "tls_client_hello",
            l7 = "tls",
            positions = "0,1",
            repeats = 260,
            ipId = "rnd",
        ),
    )

    fun getBuiltInProfiles(): List<Zapret2ProfileDefinition> = builtIns.toList()

    fun find(profileId: String): Zapret2ProfileDefinition? =
        builtIns.firstOrNull { it.id == profileId }

    fun isBuiltIn(profileId: String): Boolean = find(profileId) != null

    fun validate(profile: Zapret2ProfileDefinition): Zapret2ProfileValidationResult {
        if (profile.name.isBlank() || profile.name.trim().length > 80) {
            return invalid("Profile name is required and must be 80 characters or fewer.")
        }
        if (!tokenRegex.matches(profile.payload)) {
            return invalid("Payload must use a Zapret2 token.")
        }
        if (!tokenRegex.matches(profile.l7)) {
            return invalid("L7 must use a Zapret2 token.")
        }
        if (!positionsRegex.matches(profile.positions)) {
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
        if (profile.destinationScope !in setOf("node", "all")) {
            return invalid("Destination scope must be node or all.")
        }
        if (profile.interfaceName.length > 128) {
            return invalid("Interface name is too long.")
        }
        profile.luaDesync.forEach { expression ->
            if (!luaDesyncRegex.matches(expression)) {
                return invalid("Invalid Zapret2 Lua desync expression.")
            }
            val function = expression.substringBefore(':')
            if (function !in allowedLuaFunctions) {
                return invalid("Unsupported Zapret2 Lua function: $function")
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
