package com.v2ray.ang.ui.bypass

import android.content.Intent
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.v2ray.ang.R
import com.v2ray.ang.bypass.ConnectionLabManager
import com.v2ray.ang.bypass.ConnectionLabResult
import com.v2ray.ang.bypass.ConnectionStrategyManager
import com.v2ray.ang.bypass.ConnectionTestStatus
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.ui.base.HelperBaseComponentActivity
import kotlinx.coroutines.launch

class ConnectionLabActivity : HelperBaseComponentActivity() {
    @Composable
    override fun ScreenContent() {
        val guid = remember { intent.getStringExtra(EXTRA_GUID).orEmpty() }
        val profile = remember(guid) { MmkvManager.decodeServerConfig(guid) }
        val scope = rememberCoroutineScope()
        var result by remember { mutableStateOf<ConnectionLabResult?>(null) }
        var testing by remember { mutableStateOf(false) }

        if (profile == null) {
            Column(Modifier.padding(16.dp)) {
                Text(getString(R.string.connection_lab_missing_profile))
            }
            return
        }

        val strategies = remember(profile) { ConnectionStrategyManager.getCompatibleStrategies(profile) }
        var selectedId by remember(guid, profile) {
            mutableStateOf(ConnectionStrategyManager.getPreferredStrategyId(guid, profile))
        }

        Column(
            modifier = Modifier
                .verticalScroll(rememberScrollState())
                .padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp),
        ) {
            Text(
                text = getString(R.string.connection_lab_title),
                style = MaterialTheme.typography.headlineSmall,
            )
            Text(
                text = profile.remarks.ifBlank { getString(R.string.connection_lab_profile) },
                style = MaterialTheme.typography.titleMedium,
            )
            Text(getString(R.string.connection_lab_selected_hint))

            strategies.forEach { strategy ->
                val selected = strategy.id == selectedId
                OutlinedButton(
                    modifier = Modifier.fillMaxWidth(),
                    enabled = !testing,
                    onClick = {
                        if (ConnectionStrategyManager.setPreferredStrategyId(guid, profile, strategy.id)) {
                            selectedId = ConnectionStrategyManager.getPreferredStrategyId(guid, profile)
                            result = null
                        }
                    },
                ) {
                    Text((if (selected) "✓ " else "") + strategy.name)
                }
            }

            Spacer(Modifier.height(4.dp))
            Button(
                modifier = Modifier.fillMaxWidth(),
                enabled = !testing && selectedId.isNotBlank(),
                onClick = {
                    testing = true
                    result = null
                    scope.launch {
                        try {
                            result = ConnectionLabManager.test(this@ConnectionLabActivity, guid, selectedId)
                        } finally {
                            testing = false
                        }
                    }
                },
            ) {
                Text(if (testing) getString(R.string.connection_lab_testing) else getString(R.string.connection_lab_smart_test))
            }

            result?.let { test ->
                val label = when (test.status) {
                    ConnectionTestStatus.PASS -> getString(R.string.connection_lab_pass)
                    ConnectionTestStatus.FAIL -> getString(R.string.connection_lab_fail)
                    ConnectionTestStatus.ISOLATION_LIMITATION -> getString(R.string.connection_lab_isolation)
                    ConnectionTestStatus.CANCELLED -> getString(R.string.connection_lab_cancelled)
                    ConnectionTestStatus.RUNNING -> getString(R.string.connection_lab_testing)
                    ConnectionTestStatus.IDLE -> ""
                }
                Text(
                    text = buildString {
                        append(label)
                        if (test.stage.isNotBlank()) append(" · ").append(test.stage)
                        if (test.reason.isNotBlank()) append("\n").append(test.reason)
                        if (test.evidence.isNotBlank()) append("\n").append(test.evidence)
                    },
                    style = MaterialTheme.typography.bodyMedium,
                )
            }
        }
    }

    companion object {
        const val EXTRA_GUID = "connection_lab_guid"

        fun intent(context: android.content.Context, guid: String): Intent =
            Intent(context, ConnectionLabActivity::class.java).putExtra(EXTRA_GUID, guid)
    }
}
