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
                if (state.busy) {
                    LinearProgressIndicator(Modifier.fillMaxWidth())
                    Button(onClick = { model.dispatch(ConnectionLabAction.Cancel) }) { Text(stringResource(R.string.action_cancel)) }
                }
                state.result?.let { Text(stringResource(R.string.parity_test_result, it.status.name, it.stage, it.elapsedMillis)) }
                if (state.fields.isNotEmpty()) {
                    Text(stringResource(R.string.parity_domain_title), style = MaterialTheme.typography.titleMedium)
                    state.fields.forEach { field ->
                        OutlinedButton(onClick = { model.dispatch(ConnectionLabAction.PickField(field)) }, enabled = !state.busy) {
                            val label = when (field) {
                                DomainCandidateField.SNI -> R.string.parity_domain_sni
                                DomainCandidateField.HOST -> R.string.parity_domain_host
                                DomainCandidateField.GRPC_AUTHORITY -> R.string.parity_domain_grpc
                            }
                            Text((if (field == state.field) "✓ " else "") + stringResource(label))
                        }
                    }
                    OutlinedTextField(manual, { manual = it }, label = { Text(stringResource(R.string.parity_hostname)) }, modifier = Modifier.fillMaxWidth())
                    Button(onClick = { model.dispatch(ConnectionLabAction.Resolve(manual)) }, enabled = !state.busy && manual.isNotBlank()) {
                        Text(stringResource(R.string.parity_verify_hostname))
                    }
                    state.candidates.forEach { candidate ->
                        key(candidate) {
                            OutlinedButton(onClick = { model.dispatch(ConnectionLabAction.Resolve(candidate)) }, enabled = !state.busy) { Text(candidate) }
                            if (candidate in state.verifiedCandidates) {
                                Button(onClick = { model.dispatch(ConnectionLabAction.Apply(candidate)) }, enabled = !state.busy) {
                                    Text(stringResource(R.string.parity_apply_hostname, candidate))
                                }
                            }
                        }
                    }
                    if (manual in state.verifiedCandidates) Button(onClick = { model.dispatch(ConnectionLabAction.Apply(manual)) }, enabled = !state.busy) {
                        Text(stringResource(R.string.parity_apply_hostname, manual))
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
        id = "custom:zapret2:${java.util.UUID.randomUUID()}", name = getString(R.string.parity_new_profile),
        payload = "tls_client_hello", l7 = "tls", positions = "0,midsld", repeats = 260, ipId = "rnd"))

    companion object {
        const val EXTRA_GUID = "connection_lab_guid"
        fun intent(context: android.content.Context, guid: String): android.content.Intent =
            android.content.Intent(context, ConnectionLabActivity::class.java).putExtra(EXTRA_GUID, guid)
    }
}
