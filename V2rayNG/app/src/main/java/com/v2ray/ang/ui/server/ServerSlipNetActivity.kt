package com.v2ray.ang.ui.server

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.material3.Button
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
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
import com.v2ray.ang.ui.compose.FormTextField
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
            port = AppConfig.PORT_SLIPNET
            if (remarks.isBlank()) remarks = SlipNetFmt.displayName(address)
        }

        var resolverIp by rememberSaveable { mutableStateOf("1.1.1.1") }
        var scanOutput by rememberSaveable { mutableStateOf("") }
        var scanning by rememberSaveable { mutableStateOf(false) }

        ServerEditorScaffold(
            title = "SlipNet",
            onSaveClick = { saveServer(uiState) }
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
                isError = uiState.isAddressError
            )

            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                FormTextField(
                    label = stringResource(R.string.slipnet_resolver_ip),
                    value = resolverIp,
                    onValueChange = { resolverIp = it }
                )
                Button(
                    enabled = !scanning,
                    onClick = {
                        val profile = uiState.toProfileItem(initialConfig).copy(
                            configType = EConfigType.SLIPNET,
                            serverPort = AppConfig.PORT_SLIPNET,
                        )
                        if (!SlipNetFmt.isSupported(profile.server)) {
                            toast(R.string.slipnet_invalid_uri)
                            return@Button
                        }

                        scanning = true
                        scanOutput = ""
                        scope.launch {
                            val result = withContext(Dispatchers.IO) {
                                SlipNetRuntimeManager.scanResolver(
                                    context = this@ServerSlipNetActivity,
                                    profile = profile,
                                    resolverIp = resolverIp,
                                )
                            }
                            scanOutput = if (result.output.isBlank()) result.message else result.output
                            scanning = false
                        }
                    }
                ) {
                    Text(stringResource(R.string.slipnet_scan))
                }
                if (scanOutput.isNotBlank()) {
                    Text(scanOutput)
                }
            }
        }
    }

    override fun validateProtocolConfig(config: ProfileItem): Boolean {
        if (!SlipNetFmt.isSupported(config.server)) {
            toast(R.string.slipnet_invalid_uri)
            return false
        }
        config.serverPort = AppConfig.PORT_SLIPNET
        return true
    }
}
