package com.v2ray.ang.ui.bypass

import android.os.Bundle
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.v2ray.ang.R
import com.v2ray.ang.bypass.ConnectionTestStatus
import com.v2ray.ang.bypass.DomainCandidateField
import com.v2ray.ang.bypass.Zapret2ProfileDefinition
import com.v2ray.ang.ui.base.HelperBaseComponentActivity
import com.v2ray.ang.util.JsonUtil

class ConnectionLabActivity : HelperBaseComponentActivity() {
    private val model by lazy { ViewModelProvider(this)[ConnectionLabViewModel::class.java] }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        model.open(intent.getStringExtra(EXTRA_GUID).orEmpty())
    }

    @Composable
    override fun ScreenContent() {
        val state by model.state.collectAsStateWithLifecycle()
        var manual by rememberSaveable { mutableStateOf("") }
        var automatic by rememberSaveable { mutableStateOf(true) }
        var custom by rememberSaveable { mutableStateOf("") }
        Scaffold { innerPadding ->
            Column(Modifier.fillMaxSize().padding(innerPadding).consumeWindowInsets(innerPadding)
                .imePadding().verticalScroll(rememberScrollState()).padding(16.dp),
                verticalArrangement = Arrangement.spacedBy(10.dp)) {
                Text(stringResource(R.string.connection_lab_title), style = MaterialTheme.typography.headlineSmall)
                Text(state.name, style = MaterialTheme.typography.titleMedium)
                if (state.loading) LinearProgressIndicator(Modifier.fillMaxWidth())
                state.notice?.let { Text(stringResource(it)) }
                Text(stringResource(R.string.connection_lab_selected_hint))
                state.strategies.forEach { strategy ->
                    key(strategy.id) {
                        OutlinedButton(onClick = { model.dispatch(ConnectionLabAction.PickStrategy(strategy.id)) },
                            enabled = !state.busy, modifier = Modifier.fillMaxWidth()) {
                            Text((if (strategy.id == state.selectedId) "✓ " else "") + strategy.name)
                        }
                    }
                }
                Button(onClick = { model.dispatch(ConnectionLabAction.Test) }, enabled = !state.busy && state.selectedId.isNotBlank()) {
                    Text(stringResource(R.string.connection_lab_smart_test))
                }
                if (state.busy && state.batchTotal == 0) {
                    LinearProgressIndicator(Modifier.fillMaxWidth())
                    Button(onClick = { model.dispatch(ConnectionLabAction.Cancel) }) {
                        Text(stringResource(R.string.action_cancel))
                    }
                }
                state.result?.let { Text(stringResource(R.string.parity_test_result, it.status.name, it.stage, it.elapsedMillis)) }
                if (state.fields.isNotEmpty()) {
                    Text(stringResource(R.string.parity_domain_title), style = MaterialTheme.typography.titleMedium)
                    Text(
                        "Choose exactly what this profile may vary. Automatic discovery is provider-aware and never scans arbitrary internet domains.",
                        style = MaterialTheme.typography.bodySmall,
                    )
                    state.fields.forEach { field ->
                        OutlinedButton(
                            onClick = { model.dispatch(ConnectionLabAction.PickField(field)) },
                            enabled = !state.busy,
                            modifier = Modifier.fillMaxWidth(),
                        ) {
                            val label = when (field) {
                                DomainCandidateField.SNI -> stringResource(R.string.parity_domain_sni)
                                DomainCandidateField.HOST -> stringResource(R.string.parity_domain_host)
                                DomainCandidateField.GRPC_AUTHORITY -> stringResource(R.string.parity_domain_grpc)
                                DomainCandidateField.DIAL_MODE -> "Decoy222 / dialMode"
                            }
                            Text((if (field == state.field) "✓ " else "") + label)
                        }
                    }

                    state.capability?.let { capability ->
                        Text(capability.reason, style = MaterialTheme.typography.bodySmall)
                        val provider = capability.providerLabel ?: "Not identified"
                        val evidence = capability.providerEvidence
                            ?.takeIf { it.isNotBlank() }
                            ?.let { "\n" + it }
                            .orEmpty()
                        Text("Provider: " + provider + evidence, style = MaterialTheme.typography.bodySmall)
                    }

                    OutlinedTextField(
                        value = manual,
                        onValueChange = { manual = it },
                        label = { Text("Domains (comma / newline separated)") },
                        placeholder = { Text("example.com, front.example.net") },
                        modifier = Modifier.fillMaxWidth(),
                        minLines = 3,
                        maxLines = 7,
                        enabled = !state.busy,
                    )

                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        horizontalArrangement = Arrangement.SpaceBetween,
                    ) {
                        Column(Modifier.weight(1f)) {
                            Text("Automatic provider-aware discovery")
                            Text(
                                if (state.capability?.automaticDiscovery == true)
                                    "Only candidates from the detected provider class are added."
                                else
                                    "Provider not identified: automatic mode adds nothing; your list still works.",
                                style = MaterialTheme.typography.bodySmall,
                            )
                        }
                        Switch(
                            checked = automatic,
                            onCheckedChange = { automatic = it },
                            enabled = !state.busy,
                        )
                    }

                    Button(
                        onClick = { model.dispatch(ConnectionLabAction.ScanCandidates(manual, automatic)) },
                        enabled = !state.busy && state.field != null,
                        modifier = Modifier.fillMaxWidth(),
                    ) {
                        Text("Scan candidates")
                    }

                    if (state.busy && state.batchTotal > 0) {
                        LinearProgressIndicator(Modifier.fillMaxWidth())
                        Text(
                            "Testing " + state.batchCompleted + " / " + state.batchTotal +
                                " · stops after 5 working candidates",
                        )
                        Button(onClick = { model.dispatch(ConnectionLabAction.Cancel) }) {
                            Text(stringResource(R.string.action_cancel))
                        }
                    }

                    if (state.sourceSummary.isNotBlank()) {
                        Text(state.sourceSummary, style = MaterialTheme.typography.bodySmall)
                    }

                    val ranked = state.batchResults.sortedWith(
                        compareBy<DomainBatchResult> { it.status != ConnectionTestStatus.PASS }
                            .thenBy { it.elapsedMillis }
                    )
                    if (ranked.any { it.status == ConnectionTestStatus.PASS }) {
                        Button(
                            onClick = { model.dispatch(ConnectionLabAction.ApplyBest) },
                            enabled = !state.busy,
                            modifier = Modifier.fillMaxWidth(),
                        ) {
                            Text("Apply Best")
                        }
                    }
                    ranked.forEach { item ->
                        key(item.candidate) {
                            Column(
                                modifier = Modifier.fillMaxWidth(),
                                verticalArrangement = Arrangement.spacedBy(4.dp),
                            ) {
                                Text(
                                    (if (item.status == ConnectionTestStatus.PASS) "✓ " else "× ") +
                                        item.candidate + " · " + item.elapsedMillis + " ms",
                                )
                                if (item.evidence.isNotBlank()) {
                                    Text(item.evidence, style = MaterialTheme.typography.bodySmall)
                                }
                                if (item.status == ConnectionTestStatus.PASS) {
                                    OutlinedButton(
                                        onClick = { model.dispatch(ConnectionLabAction.Apply(item.candidate)) },
                                        enabled = !state.busy,
                                    ) {
                                        Text(stringResource(R.string.parity_apply_hostname, item.candidate))
                                    }
                                }
                            }
                        }
                    }

                    if (state.batchResults.isEmpty() && state.candidates.isNotEmpty()) {
                        Text("Previously verified/current candidates", style = MaterialTheme.typography.bodySmall)
                        state.candidates.take(8).forEach { candidate ->
                            OutlinedButton(
                                onClick = { model.dispatch(ConnectionLabAction.Resolve(candidate)) },
                                enabled = !state.busy,
                            ) {
                                Text(candidate)
                            }
                        }
                    }
                }
                Text(stringResource(R.string.parity_custom_title), style = MaterialTheme.typography.titleMedium)
                state.customProfiles.forEach { profile ->
                    key(profile.id) {
                        Text(profile.name)
                        OutlinedButton(onClick = { custom = JsonUtil.toJson(profile) }, enabled = !state.busy) { Text(stringResource(R.string.parity_edit)) }
                        OutlinedButton(onClick = { model.dispatch(ConnectionLabAction.DeleteCustom(profile.id)) }, enabled = !state.busy) { Text(stringResource(R.string.parity_delete)) }
                    }
                }
                OutlinedButton(onClick = { custom = customTemplate() }, enabled = !state.busy) { Text(stringResource(R.string.parity_new_profile)) }
                OutlinedTextField(custom, { custom = it }, label = { Text(stringResource(R.string.parity_profile_json)) }, modifier = Modifier.fillMaxWidth(), minLines = 4)
                Button(onClick = { model.dispatch(ConnectionLabAction.SaveCustom(custom)) }, enabled = !state.busy && custom.isNotBlank()) { Text(stringResource(R.string.parity_save)) }
            }
        }
    }

    private fun customTemplate(): String = JsonUtil.toJson(Zapret2ProfileDefinition(
        id = "custom:zapret2:${java.util.UUID.randomUUID()}",
        name = getString(R.string.parity_new_profile),
        payload = "tls_client_hello",
        l7 = "tls",
        positions = "1,midsld",
        repeats = 1,
        ipId = "rnd",
        luaDesync = listOf("multisplit:pos=1,midsld"),
    ))

    companion object {
        const val EXTRA_GUID = "connection_lab_guid"
        fun intent(context: android.content.Context, guid: String): android.content.Intent =
            android.content.Intent(context, ConnectionLabActivity::class.java).putExtra(EXTRA_GUID, guid)
    }
}
