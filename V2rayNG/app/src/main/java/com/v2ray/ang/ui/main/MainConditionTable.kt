package com.v2ray.ang.ui.main

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.selection.selectable
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.runtime.key
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.*
import androidx.compose.ui.unit.dp
import com.v2ray.ang.R
import com.v2ray.ang.bypass.ConnectionTestStatus
import com.v2ray.ang.bypass.ProfilePresentation
import com.v2ray.ang.ui.bypass.*

/** Ordinary main-list selections; the existing start/stop button connects the selected pair. */
@Composable
internal fun MainConditionTable(node: MatrixNode, state: ConnectionCenterState, dispatch: (ConnectionCenterAction) -> Unit) {
    Column(Modifier.fillMaxWidth().padding(horizontal = 12.dp).testTag("main-conditions-${node.id}")) {
        node.conditions.forEach { condition -> key(node.id, condition.target.strategyId) {
            val selected = state.selectedNodeId == node.id && node.selectedStrategyId == condition.target.strategyId
            val live = state.live?.nodeId == node.id && state.live?.strategyId == condition.target.strategyId
            val label = stringResource(R.string.v2_select_condition, node.name, condition.strategy.name)
            Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
                Row(Modifier.weight(1f).selectable(selected, enabled = !state.busy, role = Role.RadioButton,
                    onClick = { dispatch(ConnectionCenterAction.Select(condition.target)) })
                    .semantics(mergeDescendants = true) { contentDescription = label }
                    .testTag("main-condition-${node.id}-${condition.target.strategyId}").padding(vertical = 8.dp),
                    verticalAlignment = Alignment.CenterVertically) {
                    RadioButton(selected, onClick = null)
                    Column(Modifier.weight(1f)) {
                        Text(condition.strategy.name, style = MaterialTheme.typography.bodyMedium)
                        if (live) Text(stringResource(R.string.v2_live), color = MaterialTheme.colorScheme.primary)
                        val result = condition.result
                        Text(when {
                            result?.realDelayMillis != null -> stringResource(R.string.server_test_delay_value, result.realDelayMillis!!)
                            result == null -> stringResource(R.string.v2_not_tested)
                            result.status == ConnectionTestStatus.ISOLATION_LIMITATION -> stringResource(R.string.v2_test_isolation)
                            result.status == ConnectionTestStatus.CANCELLED -> stringResource(R.string.v2_test_cancelled)
                            else -> stringResource(R.string.v2_test_failed)
                        }, color = if (result?.status == ConnectionTestStatus.FAIL) MaterialTheme.colorScheme.error else MaterialTheme.colorScheme.onSurfaceVariant)
                    }
                }
                val testLabel = stringResource(R.string.v2_test_condition, node.name, condition.strategy.name)
                TextButton(onClick = { dispatch(ConnectionCenterAction.Test(condition.target)) }, enabled = !state.busy,
                    modifier = Modifier.semantics { contentDescription = testLabel }) {
                    Text(stringResource(R.string.v2_test))
                }
            }
            condition.result?.reason?.takeIf { it.isNotBlank() }?.let {
                Text(ProfilePresentation.diagnostic(it), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.error)
            }
            HorizontalDivider()
        } }
    }
}
