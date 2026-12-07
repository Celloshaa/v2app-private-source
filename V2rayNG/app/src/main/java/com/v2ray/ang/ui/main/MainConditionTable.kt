package com.v2ray.ang.ui.main

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.selection.selectable
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.runtime.key
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.focus.FocusRequester
import androidx.compose.ui.focus.focusRequester
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.*
import androidx.compose.ui.unit.dp
import com.v2ray.ang.R
import com.v2ray.ang.bypass.ConnectionTestStatus
import com.v2ray.ang.bypass.ProfilePresentation
import com.v2ray.ang.ui.bypass.*

/** Main-list rows share the existing toolbar test menus and start/stop button. */
@Composable
internal fun MainConditionTable(node: MatrixNode, state: ConnectionCenterState, dispatch: (ConnectionCenterAction) -> Unit) {
    Column(Modifier.fillMaxWidth().padding(horizontal = 12.dp).testTag("main-conditions-${node.id}")) {
        var previousSection = 0
        node.conditions.forEach { condition -> key(node.id, condition.target.strategyId) {
            val section = when {
                condition.strategy.isSlipNetNative -> R.string.v2_section_slipnet
                condition.strategy.isDirect -> R.string.v2_section_normal
                else -> R.string.v2_section_zapret
            }
            if (section != previousSection) Text(stringResource(section),
                Modifier.padding(vertical = 6.dp), style = MaterialTheme.typography.labelLarge)
            previousSection = section
            val selected = state.selectedNodeId == node.id && node.selectedStrategyId == condition.target.strategyId
            val live = state.live?.nodeId == node.id && state.live?.strategyId == condition.target.strategyId
            val label = stringResource(R.string.v2_select_condition, node.name, condition.strategy.name)
            val requester = remember(node.id, condition.target.strategyId) { FocusRequester() }
            Row(Modifier.fillMaxWidth().height(IntrinsicSize.Min).focusRequester(requester)
                .selectable(selected, enabled = !state.testing, role = Role.RadioButton,
                    onClick = { dispatch(ConnectionCenterAction.Select(condition.target)) })
                .semantics(mergeDescendants = true) { contentDescription = label }
                .testTag("main-condition-${node.id}-${condition.target.strategyId}")
                .padding(vertical = 8.dp), verticalAlignment = Alignment.CenterVertically) {
                Box(Modifier.width(4.dp).fillMaxHeight().background(
                    if (selected) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.surface))
                Column(Modifier.weight(1f).padding(horizontal = 8.dp)) {
                    Text(condition.strategy.name, style = MaterialTheme.typography.bodyMedium)
                    if (live) Text(stringResource(R.string.v2_live), color = MaterialTheme.colorScheme.primary)
                }
                val result = condition.result
                Text(when {
                    result?.displayDelayMillis != null -> stringResource(R.string.server_test_delay_value, result.displayDelayMillis!!)
                    result == null -> stringResource(R.string.v2_not_tested)
                    result.status == ConnectionTestStatus.ISOLATION_LIMITATION -> stringResource(R.string.v2_test_isolation)
                    result.status == ConnectionTestStatus.CANCELLED -> stringResource(R.string.v2_test_cancelled)
                    else -> stringResource(R.string.v2_test_failed)
                }, modifier = Modifier.widthIn(max = 112.dp), style = MaterialTheme.typography.bodySmall,
                    color = if (result?.status == ConnectionTestStatus.FAIL) MaterialTheme.colorScheme.error else MaterialTheme.colorScheme.onSurfaceVariant)
            }
            condition.result?.reason?.takeIf { it.isNotBlank() }?.let {
                Text(ProfilePresentation.diagnostic(it), style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.error)
            }
            HorizontalDivider()
        } }
    }
}
