package com.v2ray.ang.ui.bypass

import android.app.Application
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import androidx.core.content.ContextCompat
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import com.v2ray.ang.AppConfig
import com.v2ray.ang.R
import com.v2ray.ang.bypass.*
import com.v2ray.ang.dto.TestServiceMessage
import com.v2ray.ang.extension.serializable
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.helper.MessageHelper
import com.v2ray.ang.util.JsonUtil
import com.v2ray.ang.util.Utils
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.withContext
import java.util.UUID

sealed interface ConnectionLabAction {
    data class PickStrategy(val id: String) : ConnectionLabAction
    data object Test : ConnectionLabAction
    data object Cancel : ConnectionLabAction
    data class PickField(val field: DomainCandidateField) : ConnectionLabAction
    data class Resolve(val candidate: String) : ConnectionLabAction
    data class Apply(val candidate: String) : ConnectionLabAction
    data class SaveCustom(val json: String) : ConnectionLabAction
    data class DeleteCustom(val id: String) : ConnectionLabAction
}

data class ConnectionLabUiState(
    val loading: Boolean = true,
    val name: String = "",
    val strategies: List<ConnectionStrategyItem> = emptyList(),
    val selectedId: String = "",
    val fields: List<DomainCandidateField> = emptyList(),
    val field: DomainCandidateField? = null,
    val candidates: List<String> = emptyList(),
    val verifiedCandidates: Set<String> = emptySet(),
    val customProfiles: List<Zapret2ProfileDefinition> = emptyList(),
    val busy: Boolean = false,
    val result: ConnectionLabResult? = null,
    val notice: Int? = null,
)

class ConnectionLabViewModel(application: Application) : AndroidViewModel(application) {
    private val context = application.applicationContext
    private val mutableState = MutableStateFlow(ConnectionLabUiState())
    val state = mutableState.asStateFlow()
    private var nodeId = ""
    private var requestId: String? = null
    private val receiver = object : BroadcastReceiver() {
        override fun onReceive(context: Context?, intent: Intent?) {
            if (intent == null || requestId == null || intent.getStringExtra(MessageHelper.EXTRA_REQUEST_ID) != requestId) return
            if (intent.getIntExtra("key", 0) != AppConfig.MSG_CONNECTION_LAB_RESULT) return
            val result = intent.serializable<ConnectionLabResult>("content") ?: return
            requestId = null
            mutableState.update { it.copy(busy = false, result = result) }
            refresh()
        }
    }

    init {
        ContextCompat.registerReceiver(context, receiver, IntentFilter(AppConfig.BROADCAST_ACTION_ACTIVITY), Utils.receiverFlags())
    }

    fun open(guid: String) {
        if (nodeId == guid && !state.value.loading) return
        nodeId = guid
        refresh()
    }

    private fun refresh() {
        viewModelScope.launch {
            val loaded = withContext(Dispatchers.IO) {
                val profile = MmkvManager.decodeServerConfig(nodeId) ?: return@withContext null
                val fields = DomainCandidateResolver.targets(profile)
                val field = state.value.field?.takeIf { it in fields } ?: fields.firstOrNull()
                val identity = PrivateDefaultRuntimePolicy.functionalIdentity(profile)
                state.value.copy(
                    loading = false,
                    name = ProfilePresentation.name(profile),
                    strategies = ConnectionStrategyManager.getCompatibleStrategies(profile),
                    selectedId = ConnectionStrategyManager.getPreferredStrategyId(nodeId, profile),
                    fields = fields,
                    field = field,
                    candidates = field?.let { DomainCandidateResolver.plan(context, nodeId, profile, it) }.orEmpty(),
                    verifiedCandidates = DomainCandidateResolver.results().filter {
                        it.nodeId == nodeId && it.identity == identity && it.field == field && it.fullVerified && it.status == ConnectionTestStatus.PASS
                    }.map { it.candidate }.toSet(),
                    customProfiles = Zapret2ProfileManager.getCustomProfiles(),
                )
            }
            if (loaded == null) mutableState.update { it.copy(loading = false, notice = R.string.connection_lab_missing_profile) }
            else mutableState.update { current -> loaded.copy(busy = current.busy, result = current.result, notice = current.notice) }
        }
    }

    fun dispatch(action: ConnectionLabAction) {
        if (action == ConnectionLabAction.Cancel) {
            requestId?.let { MessageHelper.sendMsg2TestService(context, TestServiceMessage(AppConfig.MSG_CONNECTION_LAB_CANCEL), it) }
            return
        }
        if (state.value.busy) return
        viewModelScope.launch {
            runCatching {
                when (action) {
                    is ConnectionLabAction.Test -> startTest()
                    is ConnectionLabAction.Resolve -> {
                        requireNotNull(DomainCandidateResolver.normalize(action.candidate))
                        requireNotNull(state.value.field)
                        startTest(action.candidate)
                    }
                    is ConnectionLabAction.PickField -> {
                        require(action.field in state.value.fields)
                        mutableState.update { it.copy(field = action.field, result = null) }
                        refresh()
                    }
                    else -> withContext(Dispatchers.IO) {
                        when (action) {
                            is ConnectionLabAction.PickStrategy -> {
                                val profile = requireNotNull(MmkvManager.decodeServerConfig(nodeId))
                                check(ConnectionStrategyManager.setPreferredStrategyId(nodeId, profile, action.id))
                            }
                            is ConnectionLabAction.Apply -> check(DomainCandidateResolver.apply(nodeId, requireNotNull(state.value.field), action.candidate))
                            is ConnectionLabAction.SaveCustom -> {
                                require(action.json.length <= 8192)
                                val profile = requireNotNull(JsonUtil.fromJson(action.json, Zapret2ProfileDefinition::class.java))
                                check(Zapret2ProfileManager.saveCustom(profile).success)
                            }
                            is ConnectionLabAction.DeleteCustom -> check(Zapret2ProfileManager.deleteCustom(action.id))
                            else -> Unit
                        }
                    }
                }
            }.onSuccess {
                if (action !is ConnectionLabAction.Test && action !is ConnectionLabAction.Resolve) refresh()
            }.onFailure { mutableState.update { it.copy(notice = R.string.parity_invalid_input, busy = false) } }
        }
    }

    private fun startTest(candidate: String = "") {
        val id = UUID.randomUUID().toString()
        requestId = id
        mutableState.update { it.copy(busy = true, result = null, notice = null) }
        MessageHelper.sendMsg2TestService(context, TestServiceMessage(
            AppConfig.MSG_CONNECTION_LAB_START,
            serverGuids = listOf(nodeId), strategyId = state.value.selectedId,
            domainField = if (candidate.isBlank()) "" else requireNotNull(state.value.field).name,
            domainCandidate = candidate,
        ), id)
    }

    override fun onCleared() {
        requestId?.let { MessageHelper.sendMsg2TestService(context, TestServiceMessage(AppConfig.MSG_CONNECTION_LAB_CANCEL), it) }
        context.unregisterReceiver(receiver)
        super.onCleared()
    }
}
