package com.v2ray.ang.ui.server

import android.widget.Toast
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import com.v2ray.ang.AppConfig
import com.v2ray.ang.R
import com.v2ray.ang.core.SlipNetRuntimeManager
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.extension.toast
import com.v2ray.ang.fmt.SlipNetFmt
import com.v2ray.ang.ui.compose.FormDropdownField
import com.v2ray.ang.ui.compose.FormTextField
import com.v2ray.ang.ui.compose.SettingsSwitchItem
import com.v2ray.ang.util.Utils
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

class ServerSlipNetActivity : BaseServerActivity() {

    override val serverConfigType: EConfigType = EConfigType.SLIPNET

    @Composable
    override fun ScreenContent() {
        val scope = rememberCoroutineScope()
        val uiState = rememberSaveable(saver = ServerUiState.Saver) {
            ServerUiState.from(initialConfig)
        }.apply {
            configType = serverConfigType
            port = SlipNetRuntimeManager.bridgePort(toProfileItem(initialConfig)).toString()
            if (remarks.isBlank()) remarks = SlipNetFmt.displayName(address)
        }

        var scannerUseConfig by rememberSaveable { mutableStateOf(true) }
        var scannerDomain by rememberSaveable { mutableStateOf("") }
        var scannerResolverFile by rememberSaveable { mutableStateOf("") }
        var scannerSingleIp by rememberSaveable { mutableStateOf("") }
        var scannerIps by rememberSaveable { mutableStateOf("") }
        var scannerTimeoutMs by rememberSaveable { mutableStateOf("") }
        var scannerConcurrency by rememberSaveable { mutableStateOf("") }
        var scannerDnsPort by rememberSaveable { mutableStateOf("") }
        var scannerE2E by rememberSaveable { mutableStateOf(false) }
        var scannerE2EOnly by rememberSaveable { mutableStateOf(false) }
        var scannerPubKey by rememberSaveable { mutableStateOf("") }
        var scannerMode by rememberSaveable { mutableStateOf("DNSTT") }
        var scannerE2EConcurrency by rememberSaveable { mutableStateOf("") }
        var scannerE2ETimeoutMs by rememberSaveable { mutableStateOf("") }
        var scannerE2EUrl by rememberSaveable { mutableStateOf("") }
        var scannerE2EThreshold by rememberSaveable { mutableStateOf("") }
        var scannerVerify by rememberSaveable { mutableStateOf(false) }
        var scannerPrismTimeoutMs by rememberSaveable { mutableStateOf("") }
        var scannerProbes by rememberSaveable { mutableStateOf("") }
        var scannerThreshold by rememberSaveable { mutableStateOf("") }
        var scannerResponseSize by rememberSaveable { mutableStateOf("") }
        var scannerPrefilter by rememberSaveable { mutableStateOf(false) }
        var scannerMaxQuerySize by rememberSaveable { mutableStateOf("") }
        var scannerOutputPath by rememberSaveable { mutableStateOf("") }
        var scanOutput by remember { mutableStateOf("") }
        var scanning by remember { mutableStateOf(false) }

        ServerEditorScaffold(
            title = "SlipNet",
            onSaveClick = {
                if (validateEditorState(uiState)) saveServer(uiState)
            }
        ) {
            FormTextField(
                label = stringResource(R.string.server_lab_remarks),
                value = uiState.remarks,
                onValueChange = { uiState.remarks = it },
                isError = uiState.isRemarksError
            )
            FormTextField(
                label = stringResource(R.string.slipnet_uri),
                value = uiState.address,
                onValueChange = { uiState.address = it },
                isError = uiState.isAddressError,
                supportingText = "Opaque SlipNet v2.5.5 profile. V2App does not reinterpret protocol fields."
            )

            Text("Connection overrides", style = MaterialTheme.typography.titleMedium)
            Text(
                "Leave advanced values blank to keep the profile and pinned CLI defaults authoritative.",
                style = MaterialTheme.typography.bodySmall
            )
            FormTextField("DNS override (--dns)", uiState.slipNetDns, { uiState.slipNetDns = it })
            SettingsSwitchItem(
                title = "Direct / authoritative mode (--direct)",
                checked = uiState.slipNetDirect,
                onCheckedChange = { uiState.slipNetDirect = it }
            )
            FormTextField("Listen host (--host)", uiState.slipNetHost, { uiState.slipNetHost = it },
                placeholder = AppConfig.LOOPBACK)
            FormTextField("Listen port (--port)", uiState.slipNetPort, { uiState.slipNetPort = it },
                placeholder = AppConfig.PORT_SLIPNET)
            FormTextField("uTLS fingerprint (--utls)", uiState.slipNetUtls, { uiState.slipNetUtls = it })
            FormTextField("Max query size (--max-query-size)", uiState.slipNetMaxQuerySize,
                { uiState.slipNetMaxQuerySize = it })
            FormTextField("Max QNAME length (--max-qname-len)", uiState.slipNetMaxQnameLen,
                { uiState.slipNetMaxQnameLen = it })
            FormDropdownField(
                label = "Resolver mode (--resolver-mode)",
                value = uiState.slipNetResolverMode,
                options = listOf("", "fast", "reliable"),
                onValueChange = { uiState.slipNetResolverMode = it }
            )
            FormTextField("Spread count (--spread-count)", uiState.slipNetSpreadCount,
                { uiState.slipNetSpreadCount = it })
            FormDropdownField(
                label = "VayDNS record type (--vaydns-record-type)",
                value = uiState.slipNetVayRecordType,
                options = listOf("", "txt", "cname", "a", "aaaa", "mx", "ns", "srv", "null", "caa"),
                onValueChange = { uiState.slipNetVayRecordType = it }
            )
            FormTextField("VayDNS RPS (--vaydns-rps)", uiState.slipNetVayRps,
                { uiState.slipNetVayRps = it })
            SettingsSwitchItem(
                title = "VayDNS DNSTT compatibility",
                checked = uiState.slipNetVayDnsttCompat,
                onCheckedChange = { uiState.slipNetVayDnsttCompat = it }
            )
            FormTextField("VayDNS idle timeout", uiState.slipNetVayIdleTimeout,
                { uiState.slipNetVayIdleTimeout = it })
            FormTextField("VayDNS keepalive", uiState.slipNetVayKeepalive,
                { uiState.slipNetVayKeepalive = it })
            FormTextField("VayDNS UDP timeout", uiState.slipNetVayUdpTimeout,
                { uiState.slipNetVayUdpTimeout = it })
            FormTextField("VayDNS max labels", uiState.slipNetVayMaxLabels,
                { uiState.slipNetVayMaxLabels = it })
            FormTextField("VayDNS client ID size", uiState.slipNetVayClientIdSize,
                { uiState.slipNetVayClientIdSize = it })

            Text("SlipNet scanner", style = MaterialTheme.typography.titleMedium)
            Text(
                "With all resolver overrides blank, Scan uses the resolver list embedded in the pinned SlipNet CLI.",
                style = MaterialTheme.typography.bodySmall
            )
            SettingsSwitchItem(
                title = "Use current profile (--config)",
                checked = scannerUseConfig,
                onCheckedChange = { scannerUseConfig = it }
            )
            if (!scannerUseConfig) {
                FormTextField("Tunnel domain (--domain)", scannerDomain, { scannerDomain = it })
            }
            FormTextField("Resolver file (--ips)", scannerResolverFile, { scannerResolverFile = it })
            FormTextField("Single resolver IP (--ip)", scannerSingleIp, { scannerSingleIp = it })
            FormTextField(
                "Pasted resolver IP list (--ips)",
                scannerIps,
                { scannerIps = it },
                placeholder = "Comma, whitespace, semicolon or newline separated",
                maxLines = 8
            )
            FormTextField("Timeout ms (--timeout)", scannerTimeoutMs, { scannerTimeoutMs = it })
            FormTextField("Concurrency (--concurrency)", scannerConcurrency, { scannerConcurrency = it })
            FormTextField("DNS port (--port)", scannerDnsPort, { scannerDnsPort = it })
            SettingsSwitchItem(title = "E2E test (--e2e)", checked = scannerE2E,
                onCheckedChange = { scannerE2E = it })
            SettingsSwitchItem(title = "E2E only (--e2e-only)", checked = scannerE2EOnly,
                onCheckedChange = { scannerE2EOnly = it })
            FormTextField("Public key (--pubkey)", scannerPubKey, { scannerPubKey = it })
            FormDropdownField(
                label = "Scanner tunnel mode",
                value = scannerMode,
                options = listOf("DNSTT", "NoizDNS", "VayDNS"),
                onValueChange = { scannerMode = it }
            )
            FormTextField("E2E concurrency", scannerE2EConcurrency, { scannerE2EConcurrency = it })
            FormTextField("E2E timeout ms", scannerE2ETimeoutMs, { scannerE2ETimeoutMs = it })
            FormTextField("E2E URL", scannerE2EUrl, { scannerE2EUrl = it })
            FormTextField("E2E threshold (0-6)", scannerE2EThreshold, { scannerE2EThreshold = it })
            SettingsSwitchItem(title = "Server-verified Prism scan (--verify)", checked = scannerVerify,
                onCheckedChange = { scannerVerify = it })
            FormTextField("Prism timeout ms", scannerPrismTimeoutMs, { scannerPrismTimeoutMs = it })
            FormTextField("Probes", scannerProbes, { scannerProbes = it })
            FormTextField("Required passing probes", scannerThreshold, { scannerThreshold = it })
            FormTextField("Response size (0 or 200-4096)", scannerResponseSize,
                { scannerResponseSize = it })
            SettingsSwitchItem(title = "DNS prefilter (--prefilter)", checked = scannerPrefilter,
                onCheckedChange = { scannerPrefilter = it })
            FormTextField("Scanner max query size", scannerMaxQuerySize, { scannerMaxQuerySize = it })
            FormTextField("Output path (--output, optional)", scannerOutputPath, { scannerOutputPath = it })

            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    Button(
                        enabled = !scanning,
                        onClick = {
                            if (!validateEditorState(uiState)) return@Button
                            val profile = uiState.toProfileItem(initialConfig).copy(configType = EConfigType.SLIPNET)
                            if (!validateProtocolConfig(profile)) return@Button

                            val options = try {
                                SlipNetRuntimeManager.ScanOptions(
                                    useConfig = scannerUseConfig,
                                    domain = scannerDomain.trim().ifBlank { null },
                                    resolverFile = scannerResolverFile.trim().ifBlank { null },
                                    resolverIp = scannerSingleIp.trim().ifBlank { null },
                                    resolverIps = scannerIps.trim().ifBlank { null },
                                    timeoutMs = optionalInt(scannerTimeoutMs, "Timeout", 1),
                                    concurrency = optionalInt(scannerConcurrency, "Concurrency", 1),
                                    dnsPort = optionalInt(scannerDnsPort, "DNS port", 1, 65535),
                                    e2e = scannerE2E,
                                    e2eOnly = scannerE2EOnly,
                                    publicKey = scannerPubKey.trim().ifBlank { null },
                                    noizDns = scannerMode == "NoizDNS",
                                    vayDns = scannerMode == "VayDNS",
                                    e2eConcurrency = optionalInt(scannerE2EConcurrency, "E2E concurrency", 1),
                                    e2eTimeoutMs = optionalInt(scannerE2ETimeoutMs, "E2E timeout", 1),
                                    e2eUrl = scannerE2EUrl.trim().ifBlank { null },
                                    e2eThreshold = optionalInt(scannerE2EThreshold, "E2E threshold", 0, 6),
                                    verify = scannerVerify,
                                    prismTimeoutMs = optionalInt(scannerPrismTimeoutMs, "Prism timeout", 1),
                                    probes = optionalInt(scannerProbes, "Probes", 1),
                                    threshold = optionalInt(scannerThreshold, "Threshold", 1),
                                    responseSize = optionalResponseSize(scannerResponseSize),
                                    prefilter = scannerPrefilter,
                                    maxQuerySize = optionalInt(scannerMaxQuerySize, "Max query size", 50),
                                    outputPath = scannerOutputPath.trim().ifBlank { null },
                                )
                            } catch (e: IllegalArgumentException) {
                                showValidationError(e.message.orEmpty())
                                return@Button
                            }

                            if (!options.resolverIp.isNullOrBlank() && !Utils.isPureIpAddress(options.resolverIp.orEmpty())) {
                                showValidationError("Single resolver must be an IP address.")
                                return@Button
                            }

                            scanning = true
                            scanOutput = ""
                            scope.launch {
                                val result = withContext(Dispatchers.IO) {
                                    SlipNetRuntimeManager.scan(
                                        context = this@ServerSlipNetActivity,
                                        profile = profile,
                                        options = options,
                                        onOutput = { line ->
                                            runOnUiThread {
                                                if (scanOutput.length < 65_536) {
                                                    scanOutput += if (scanOutput.isEmpty()) line else "\n$line"
                                                }
                                            }
                                        },
                                    )
                                }
                                scanOutput = result.output.ifBlank { result.message }
                                scanning = false
                            }
                        }
                    ) {
                        Text(stringResource(R.string.slipnet_scan))
                    }
                    OutlinedButton(
                        enabled = scanning,
                        onClick = { SlipNetRuntimeManager.cancelScan() }
                    ) {
                        Text("Cancel scan")
                    }
                }
                if (scanOutput.isNotBlank()) {
                    Text(scanOutput, style = MaterialTheme.typography.bodySmall)
                }
            }
        }
    }

    private fun validateEditorState(state: ServerUiState): Boolean {
        return try {
            optionalInt(state.slipNetPort, "Local SOCKS port", 1, 65535)
            optionalInt(state.slipNetMaxQuerySize, "Max query size", 50)
            optionalInt(state.slipNetMaxQnameLen, "Max QNAME length", 10)
            optionalInt(state.slipNetSpreadCount, "Spread count", 1, 5)
            optionalInt(state.slipNetVayRps, "VayDNS RPS", 0)
            optionalInt(state.slipNetVayIdleTimeout, "VayDNS idle timeout", 0)
            optionalInt(state.slipNetVayKeepalive, "VayDNS keepalive", 0)
            optionalInt(state.slipNetVayUdpTimeout, "VayDNS UDP timeout", 0)
            optionalInt(state.slipNetVayMaxLabels, "VayDNS max labels", 0)
            optionalInt(state.slipNetVayClientIdSize, "VayDNS client ID size", 0)
            true
        } catch (e: IllegalArgumentException) {
            showValidationError(e.message.orEmpty())
            false
        }
    }

    private fun optionalInt(raw: String, label: String, min: Int, max: Int = Int.MAX_VALUE): Int? {
        if (raw.isBlank()) return null
        val value = raw.toIntOrNull() ?: throw IllegalArgumentException("$label must be a number.")
        if (value !in min..max) throw IllegalArgumentException("$label must be between $min and $max.")
        return value
    }

    private fun optionalResponseSize(raw: String): Int? {
        if (raw.isBlank()) return null
        val value = raw.toIntOrNull() ?: throw IllegalArgumentException("Response size must be a number.")
        if (value != 0 && value !in 200..4096) {
            throw IllegalArgumentException("Response size must be 0 or between 200 and 4096.")
        }
        return value
    }

    private fun showValidationError(message: String) {
        Toast.makeText(this, message, Toast.LENGTH_SHORT).show()
    }

    override fun validateProtocolConfig(config: ProfileItem): Boolean {
        if (!SlipNetFmt.isSupported(config.server)) {
            toast(R.string.slipnet_invalid_uri)
            return false
        }
        config.serverPort = SlipNetRuntimeManager.bridgePort(config).toString()
        return true
    }

    override fun onDestroy() {
        SlipNetRuntimeManager.cancelScan()
        super.onDestroy()
    }
}
