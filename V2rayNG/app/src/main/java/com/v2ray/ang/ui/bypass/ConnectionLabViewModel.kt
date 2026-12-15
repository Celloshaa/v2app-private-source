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
import kotlinx.coroutines.Job
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.util.ArrayDeque
import java.util.UUID

sealed interface ConnectionLabAction {
    data class PickStrategy(val id: String) : ConnectionLabAction
    data object Test : ConnectionLabAction
    data object Cancel : ConnectionLabAction
    data class PickField(val field: DomainCandidateField) : ConnectionLabAction
    data class Resolve(val candidate: String) : ConnectionLabAction
    data class ScanCandidates(val manual: String, val includeAutomatic: Boolean = true) : ConnectionLabAction
    data class Apply(val candidate: String) : ConnectionLabAction
    data object ApplyBest : ConnectionLabAction
    data class SaveCustom(val json: String) : ConnectionLabAction
    data class DeleteCustom(val id: String) : ConnectionLabAction
}

data class DomainBatchResult(
    val candidate: String,
    val status: ConnectionTestStatus,
    val elapsedMillis: Long,
    val evidence: String,
)

data class ConnectionLabUiState(
    val loading: Boolean = true,
    val name: String = "",
    val strategies: List<ConnectionStrategyItem> = emptyList(),
    val selectedId: String = "",
    val fields: List<DomainCandidateField> = emptyList(),
    val field: DomainCandidateField? = null,
    val capability: DomainCapabilityPlan? = null,
    val candidates: List<String> = emptyList(),
    val verifiedCandidates: Set<String> = emptySet(),
    val customProfiles: List<Zapret2ProfileDefinition> = emptyList(),
    val busy: Boolean = false,
    val result: ConnectionLabResult? = null,
    val notice: Int? = null,
    val sourceSummary: String = "",
    val batchTotal: Int = 0,
    val batchCompleted: Int = 0,
    val batchResults: List<DomainBatchResult> = emptyList(),
)

class ConnectionLabViewModel(application: Application) : AndroidViewModel(application) {
    private val context = application.applicationContext
    private val mutableState = MutableStateFlow(ConnectionLabUiState())
    val state = mutableState.asStateFlow()

    private var nodeId = ""
    private var requestId: String? = null
    private var actionJob: Job? = null
    private var watchdog: Job? = null
    private val batchQueue = ArrayDeque<String>()
    private var currentCandidate: String? = null
    private var batchMode = false

    private val receiver = object : BroadcastReceiver() {
        override fun onReceive(context: Context?, intent: Intent?) {
            if (intent == null || requestId == null ||
                intent.getStringExtra(MessageHelper.EXTRA_REQUEST_ID) != requestId
            ) {
                return
            }
            if (intent.getIntExtra("key", 0) != AppConfig.MSG_CONNECTION_LAB_RESULT) return
            val result = intent.serializable<ConnectionLabResult>("content") ?: return
            watchdog?.cancel()
            watchdog = null
            requestId = null

            if (batchMode) {
                val candidate = currentCandidate ?: return
                currentCandidate = null
                recordBatchResult(candidate, result)
                if (shouldFinishBatch()) finishBatch() else startNextBatch()
            } else {
                mutableState.update { it.copy(busy = false, result = result) }
                refresh()
            }
        }
    }

    init {
        ContextCompat.registerReceiver(
            context,
            receiver,
            IntentFilter(AppConfig.BROADCAST_ACTION_ACTIVITY),
            Utils.receiverFlags(),
        )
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
                    capability = field?.let { DomainCandidateResolver.capabilityPlan(context, profile, it) },
                    candidates = field?.let {
                        DomainCandidateResolver.plan(context, nodeId, profile, it)
                    }.orEmpty(),
                    verifiedCandidates = DomainCandidateResolver.results().filter {
                        it.nodeId == nodeId &&
                            it.identity == identity &&
                            it.field == field &&
                            it.fullVerified &&
                            it.status == ConnectionTestStatus.PASS
                    }.map { it.candidate }.toSet(),
                    customProfiles = Zapret2ProfileManager.getCustomProfiles(),
                )
            }
            if (loaded == null) {
                mutableState.update {
                    it.copy(loading = false, notice = R.string.connection_lab_missing_profile)
                }
            } else {
                mutableState.update { current ->
                    loaded.copy(
                        busy = current.busy,
                        result = current.result,
                        notice = current.notice,
                        sourceSummary = current.sourceSummary,
                        batchTotal = current.batchTotal,
                        batchCompleted = current.batchCompleted,
                        batchResults = current.batchResults,
                    )
                }
            }
        }
    }

    fun dispatch(action: ConnectionLabAction) {
        if (action == ConnectionLabAction.Cancel) {
            cancelWork()
            return
        }
        if (state.value.busy) return

        actionJob?.cancel()
        actionJob = viewModelScope.launch {
            runCatching {
                when (action) {
                    is ConnectionLabAction.Test -> startTest()
                    is ConnectionLabAction.Resolve -> {
                        requireNotNull(DomainCandidateResolver.normalize(action.candidate))
                        requireNotNull(state.value.field)
                        startTest(action.candidate)
                    }
                    is ConnectionLabAction.ScanCandidates -> startBatch(action)
                    is ConnectionLabAction.PickField -> {
                        require(action.field in state.value.fields)
                        mutableState.update {
                            it.copy(
                                field = action.field,
                                result = null,
                                sourceSummary = "",
                                batchTotal = 0,
                                batchCompleted = 0,
                                batchResults = emptyList(),
                            )
                        }
                        refresh()
                    }
                    else -> withContext(Dispatchers.IO) {
                        when (action) {
                            is ConnectionLabAction.PickStrategy -> {
                                val profile = requireNotNull(MmkvManager.decodeServerConfig(nodeId))
                                check(
                                    ConnectionStrategyManager.setPreferredStrategyId(
                                        nodeId,
                                        profile,
                                        action.id,
                                    )
                                )
                            }
                            is ConnectionLabAction.Apply -> check(
                                DomainCandidateResolver.apply(
                                    nodeId,
                                    requireNotNull(state.value.field),
                                    action.candidate,
                                )
                            )
                            ConnectionLabAction.ApplyBest -> applyBest()
                            is ConnectionLabAction.SaveCustom -> {
                                require(action.json.length <= 8192)
                                val profile = requireNotNull(
                                    JsonUtil.fromJson(
                                        action.json,
                                        Zapret2ProfileDefinition::class.java,
                                    )
                                )
                                check(Zapret2ProfileManager.saveCustom(profile).success)
                            }
                            is ConnectionLabAction.DeleteCustom ->
                                check(Zapret2ProfileManager.deleteCustom(action.id))
                            else -> Unit
                        }
                    }
                }
            }.onSuccess {
                if (action !is ConnectionLabAction.Test &&
                    action !is ConnectionLabAction.Resolve &&
                    action !is ConnectionLabAction.ScanCandidates
                ) {
                    refresh()
                }
            }.onFailure {
                if (it is kotlinx.coroutines.CancellationException) return@onFailure
                mutableState.update {
                    it.copy(notice = R.string.parity_invalid_input, busy = false)
                }
            }
        }
    }

    private suspend fun startBatch(action: ConnectionLabAction.ScanCandidates) {
        val field = requireNotNull(state.value.field)
        mutableState.update {
            it.copy(
                busy = true,
                result = null,
                notice = null,
                sourceSummary = "",
                batchTotal = 0,
                batchCompleted = 0,
                batchResults = emptyList(),
            )
        }
        val discovery = withContext(Dispatchers.IO) {
            val profile = requireNotNull(MmkvManager.decodeServerConfig(nodeId))
            DomainCandidateResolver.discover(
                context,
                nodeId,
                profile,
                field,
                action.manual,
                action.includeAutomatic,
            )
        }
        currentCoroutineContext().ensureActive()
        require(discovery.candidates.isNotEmpty()) { "No eligible domain candidates" }

        batchQueue.clear()
        batchQueue.addAll(discovery.candidates)
        batchMode = true
        mutableState.update {
            it.copy(
                busy = true,
                capability = discovery.capability,
                candidates = discovery.candidates,
                sourceSummary = discovery.sourceSummary,
                batchTotal = discovery.candidates.size,
                batchCompleted = 0,
                batchResults = emptyList(),
            )
        }
        startNextBatch()
    }

    private fun startNextBatch() {
        if (!batchMode || batchQueue.isEmpty()) {
            finishBatch()
            return
        }
        val candidate = batchQueue.removeFirst()
        currentCandidate = candidate
        val id = UUID.randomUUID().toString()
        requestId = id
        MessageHelper.sendMsg2TestService(
            context,
            TestServiceMessage(
                AppConfig.MSG_CONNECTION_LAB_START,
                serverGuids = listOf(nodeId),
                strategyId = state.value.selectedId,
                domainField = requireNotNull(state.value.field).name,
                domainCandidate = candidate,
            ),
            id,
        )
        watchdog?.cancel()
        watchdog = viewModelScope.launch {
            delay(BATCH_CANDIDATE_TIMEOUT_MS)
            if (batchMode && requestId == id && currentCandidate == candidate) {
                cancelRequest(id)
                requestId = null
                currentCandidate = null
                mutableState.update {
                    it.copy(
                        batchCompleted = it.batchCompleted + 1,
                        batchResults = it.batchResults + DomainBatchResult(
                            candidate,
                            ConnectionTestStatus.FAIL,
                            BATCH_CANDIDATE_TIMEOUT_MS,
                            "candidate timeout",
                        ),
                    )
                }
                if (shouldFinishBatch()) finishBatch() else startNextBatch()
            }
        }
    }

    private fun recordBatchResult(candidate: String, result: ConnectionLabResult) {
        mutableState.update {
            it.copy(
                result = result,
                batchCompleted = it.batchCompleted + 1,
                batchResults = it.batchResults + DomainBatchResult(
                    candidate = candidate,
                    status = result.status,
                    elapsedMillis = result.elapsedMillis,
                    evidence = result.evidence.ifBlank { result.reason.ifBlank { result.stage } },
                ),
            )
        }
    }

    private fun shouldFinishBatch(): Boolean =
        batchQueue.isEmpty() ||
            state.value.batchResults.count { it.status == ConnectionTestStatus.PASS } >= MAX_BATCH_SUCCESSES

    private fun finishBatch() {
        watchdog?.cancel()
        watchdog = null
        batchQueue.clear()
        batchMode = false
        currentCandidate = null
        requestId = null
        mutableState.update { it.copy(busy = false) }
        refresh()
    }

    private fun cancelWork() {
        actionJob?.cancel()
        actionJob = null
        watchdog?.cancel()
        watchdog = null
        requestId?.let(::cancelRequest)
        requestId = null
        batchQueue.clear()
        currentCandidate = null
        batchMode = false
        mutableState.update { it.copy(busy = false) }
    }

    private fun cancelRequest(id: String) {
        MessageHelper.sendMsg2TestService(
            context,
            TestServiceMessage(AppConfig.MSG_CONNECTION_LAB_CANCEL),
            id,
        )
    }

    private fun applyBest() {
        val best = state.value.batchResults
            .filter { it.status == ConnectionTestStatus.PASS }
            .minByOrNull { it.elapsedMillis }
            ?: error("No verified candidate")
        check(
            DomainCandidateResolver.apply(
                nodeId,
                requireNotNull(state.value.field),
                best.candidate,
            )
        )
    }

    private fun startTest(candidate: String = "") {
        val id = UUID.randomUUID().toString()
        requestId = id
        mutableState.update { it.copy(busy = true, result = null, notice = null) }
        MessageHelper.sendMsg2TestService(
            context,
            TestServiceMessage(
                AppConfig.MSG_CONNECTION_LAB_START,
                serverGuids = listOf(nodeId),
                strategyId = state.value.selectedId,
                domainField = if (candidate.isBlank()) "" else requireNotNull(state.value.field).name,
                domainCandidate = candidate,
            ),
            id,
        )
    }

    override fun onCleared() {
        cancelWork()
        context.unregisterReceiver(receiver)
        super.onCleared()
    }

    companion object {
        private const val BATCH_CANDIDATE_TIMEOUT_MS = 20_000L
        private const val MAX_BATCH_SUCCESSES = 5
    }
}
