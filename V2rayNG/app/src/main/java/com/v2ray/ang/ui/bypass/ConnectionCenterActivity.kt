package com.v2ray.ang.ui.bypass

import android.content.Intent
import com.v2ray.ang.bypass.ProfilePresentation
import androidx.compose.ui.platform.testTag
import android.os.Bundle
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.semantics.contentDescription
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.v2ray.ang.R
import com.v2ray.ang.bypass.ConnectionStrategyItem
import com.v2ray.ang.ui.base.HelperBaseComponentActivity
import com.v2ray.ang.ui.server.ServerSlipNetActivity

class ConnectionCenterActivity : HelperBaseComponentActivity() {
    private val model by lazy { ViewModelProvider(this)[ConnectionCenterViewModel::class.java] }

    override fun onStart() { super.onStart(); model.setVisible(true) }
    override fun onStop() { model.setVisible(false); super.onStop() }

    @Composable override fun ScreenContent() {
        val state by model.state.collectAsStateWithLifecycle()
        LaunchedEffect(state.connectGuid) {
            state.connectGuid?.let { guid ->
                setResult(RESULT_OK, Intent().putExtra(EXTRA_CONNECT_GUID, guid))
                finish()
            }
        }
        Scaffold { padding ->
            Column(Modifier.fillMaxSize().padding(padding).consumeWindowInsets(padding)
                .verticalScroll(rememberScrollState()).padding(16.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
                Text(stringResource(R.string.v2_connection_center), style = MaterialTheme.typography.headlineSmall)
                Text(stringResource(R.string.v2_center_hint))
                Text(stringResource(R.string.v2_probe_hint), style = MaterialTheme.typography.bodySmall)
                state.notice?.let { Text(stringResource(it), color = MaterialTheme.colorScheme.error) }
                if (state.loading || state.busy) LinearProgressIndicator(Modifier.fillMaxWidth())
                Button(onClick = { model.dispatch(ConnectionCenterAction.TestAll) }, enabled = !state.busy && state.nodes.isNotEmpty()) {
                    Text(stringResource(R.string.v2_test_all))
                }
                Button(onClick = { model.dispatch(ConnectionCenterAction.ConnectBest) }, enabled = (!state.busy || state.testing) && MatrixRanking.best(state.nodes) != null) {
                    Text(stringResource(R.string.v2_connect_best))
                }
                if (state.busy) OutlinedButton(onClick = { model.dispatch(ConnectionCenterAction.Cancel) }) {
                    Text(stringResource(R.string.action_cancel))
                }
                OutlinedButton(onClick = { model.dispatch(ConnectionCenterAction.Stop) }) { Text(stringResource(R.string.v2_stop)) }
                Button(onClick = { startActivity(Intent(this@ConnectionCenterActivity, ServerSlipNetActivity::class.java)) }) {
                    Text(stringResource(R.string.v2_add_slipnet))
                }
                if (!state.loading && state.nodes.isEmpty()) Text(stringResource(R.string.v2_no_profiles))
                state.nodes.forEach { node -> key(node.id) {
                    OutlinedCard(Modifier.fillMaxWidth().testTag("connection-node-${node.id}")) {
                        Column(Modifier.padding(12.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                            Text(node.name, style = MaterialTheme.typography.titleLarge)
                            if (node.slipnet) {
                                Text(stringResource(R.string.v2_slipnet), style = MaterialTheme.typography.titleMedium)
                                OutlinedButton(onClick = {
                                    startActivity(Intent(this@ConnectionCenterActivity, ServerSlipNetActivity::class.java).putExtra("guid", node.id))
                                }) { Text(stringResource(R.string.v2_slipnet_tools)) }
                            } else {
                                OutlinedButton(onClick = { startActivity(ConnectionLabActivity.intent(this@ConnectionCenterActivity, node.id)) }) {
                                    Text(stringResource(R.string.v2_details))
                                }
                            }
                            var group = ""
                            node.conditions.forEach { condition -> key(condition.target.strategyId) {
                                val nextGroup = when {
                                    condition.strategy.isSlipNetNative -> "slipnet"
                                    condition.strategy.isDirect -> "normal"
                                    else -> "zapret"
                                }
                                if (nextGroup != group && !node.slipnet) {
                                    Text(stringResource(if (nextGroup == "normal") R.string.v2_normal else R.string.v2_zapret),
                                        style = MaterialTheme.typography.titleMedium)
                                }
                                group = nextGroup
                                Text(condition.strategy.name, style = MaterialTheme.typography.titleSmall)
                                if (state.live?.nodeId == node.id && state.live?.strategyId == condition.target.strategyId) {
                                    Text(stringResource(R.string.v2_live), color = MaterialTheme.colorScheme.primary)
                                }
                                Text(condition.result?.let { stringResource(R.string.parity_test_result, it.status.name, it.stage, it.realDelayMillis ?: it.elapsedMillis) }
                                    ?: stringResource(R.string.v2_not_tested))
                                condition.result?.reason?.takeIf { it.isNotBlank() }?.let { Text(ProfilePresentation.diagnostic(it), color = MaterialTheme.colorScheme.error) }
                                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                                    val testLabel = stringResource(R.string.v2_test_condition, node.name, condition.strategy.name)
                                    val connectLabel = stringResource(R.string.v2_connect_condition, node.name, condition.strategy.name)
                                    OutlinedButton(onClick = { model.dispatch(ConnectionCenterAction.Test(condition.target)) }, enabled = !state.busy,
                                        modifier = Modifier.semantics { contentDescription = testLabel }) {
                                        Text(stringResource(R.string.v2_test))
                                    }
                                    Button(onClick = { model.dispatch(ConnectionCenterAction.Connect(condition.target)) }, enabled = !state.busy || state.testing,
                                        modifier = Modifier.semantics { contentDescription = connectLabel }) {
                                        Text(stringResource(R.string.v2_connect))
                                    }
                                }
                                HorizontalDivider()
                            } }
                        }
                    }
                } }
            }
        }
    }

    companion object { const val EXTRA_CONNECT_GUID = "v2app.connect_guid" }
}
