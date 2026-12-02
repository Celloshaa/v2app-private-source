package com.v2ray.ang.ui.bypass

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.os.Bundle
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
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.getValue
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.core.content.ContextCompat
import com.v2ray.ang.AppConfig
import com.v2ray.ang.R
import com.v2ray.ang.bypass.ConnectionLabResult
import com.v2ray.ang.bypass.ConnectionStrategyManager
import com.v2ray.ang.bypass.ConnectionTestStatus
import com.v2ray.ang.dto.TestServiceMessage
import com.v2ray.ang.extension.serializable
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.helper.MessageHelper
import com.v2ray.ang.ui.base.HelperBaseComponentActivity
import com.v2ray.ang.util.Utils
import java.util.UUID

class ConnectionLabActivity : HelperBaseComponentActivity() {
    private val resultState = mutableStateOf<ConnectionLabResult?>(null)
    private val testingState = mutableStateOf(false)

    @Volatile
    private var activeRequestId: String? = null

    private val serviceReceiver = object : BroadcastReceiver() {
        override fun onReceive(context: Context?, intent: Intent?) {
            val requestId = intent?.getStringExtra(MessageHelper.EXTRA_REQUEST_ID) ?: return
            if (requestId != activeRequestId) return

            when (intent.getIntExtra("key", 0)) {
                AppConfig.MSG_CONNECTION_LAB_RESULT -> {
                    resultState.value = intent.serializable<ConnectionLabResult>("content")
                    testingState.value = false
                    activeRequestId = null
                }

                AppConfig.MSG_CONNECTION_LAB_CANCEL -> {
                    resultState.value = ConnectionLabResult(
                        nodeId = this@ConnectionLabActivity.intent.getStringExtra(EXTRA_GUID).orEmpty(),
                        strategyId = "",
                        status = ConnectionTestStatus.CANCELLED,
                        stage = "cancelled",
                        reason = "Connection Lab request could not continue.",
                    )
                    testingState.value = false
                    activeRequestId = null
                }
            }
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        ContextCompat.registerReceiver(
            this,
            serviceReceiver,
            IntentFilter(AppConfig.BROADCAST_ACTION_ACTIVITY),
            Utils.receiverFlags(),
        )
    }

    override fun onDestroy() {
        activeRequestId?.let { requestId ->
            MessageHelper.sendMsg2TestService(
                this,
                TestServiceMessage(AppConfig.MSG_CONNECTION_LAB_CANCEL),
                requestId,
            )
        }
        activeRequestId = null
        runCatching { unregisterReceiver(serviceReceiver) }
        super.onDestroy()
    }

    @Composable
    override fun ScreenContent() {
        val guid = remember { intent.getStringExtra(EXTRA_GUID).orEmpty() }
        val profile = remember(guid) { MmkvManager.decodeServerConfig(guid) }
        val result = resultState.value
        val testing = testingState.value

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
                            resultState.value = null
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
                    val requestId = UUID.randomUUID().toString()
                    activeRequestId = requestId
                    testingState.value = true
                    resultState.value = null
                    MessageHelper.sendMsg2TestService(
                        this@ConnectionLabActivity,
                        TestServiceMessage(
                            key = AppConfig.MSG_CONNECTION_LAB_START,
                            serverGuids = listOf(guid),
                            strategyId = selectedId,
                        ),
                        requestId,
                    )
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

        fun intent(context: Context, guid: String): Intent =
            Intent(context, ConnectionLabActivity::class.java).putExtra(EXTRA_GUID, guid)
    }
}
