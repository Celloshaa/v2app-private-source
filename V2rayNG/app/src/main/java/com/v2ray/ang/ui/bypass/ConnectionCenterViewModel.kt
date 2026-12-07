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
import com.v2ray.ang.core.LauncherManager
import com.v2ray.ang.dto.TestServiceMessage
import com.v2ray.ang.dto.RealPingResult
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.extension.serializable
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.helper.MessageHelper
import com.v2ray.ang.util.JsonUtil
import com.v2ray.ang.util.Utils
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.isActive
import kotlinx.coroutines.Job
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.util.UUID

data class MatrixTarget(val nodeId: String, val strategyId: String, val identity: String)
data class MatrixRecord(val target: MatrixTarget, val result: ConnectionLabResult)
data class MatrixCondition(val target: MatrixTarget, val strategy: ConnectionStrategyItem, val result: ConnectionLabResult?)
data class MatrixNode(val id: String, val name: String, val slipnet: Boolean, val conditions: List<MatrixCondition>, val selectedStrategyId: String = "")
data class ConnectionCenterState(
    val nodes: List<MatrixNode> = emptyList(), val loading: Boolean = true,
    val busy: Boolean = false, val testing: Boolean = false, val live: RuntimeRoute? = null,
    val connectGuid: String? = null, val notice: Int? = null,
    val selectedNodeId: String? = null,
)

/** PASS records are usable only for the exact current node and strategy definitions. */
object MatrixRanking {
    fun best(nodes: List<MatrixNode>): MatrixCondition? = nodes.flatMap { it.conditions }
        .filter { it.result?.status == ConnectionTestStatus.PASS && it.result?.realDelayMillis != null }
        .minByOrNull { it.result!!.realDelayMillis ?: Long.MAX_VALUE }
}

sealed interface ConnectionCenterAction {
    data object TestAll : ConnectionCenterAction
    data class TestNodes(val nodeIds: Set<String>, val onlyTcp: Boolean = false) : ConnectionCenterAction
    data class Select(val target: MatrixTarget) : ConnectionCenterAction
    data class Test(val target: MatrixTarget) : ConnectionCenterAction
    data class Connect(val target: MatrixTarget) : ConnectionCenterAction
    data object ConnectBest : ConnectionCenterAction
    data object Cancel : ConnectionCenterAction
    data object Stop : ConnectionCenterAction
}

internal fun interruptsConditionTests(action: ConnectionCenterAction): Boolean = when (action) {
    is ConnectionCenterAction.Select, is ConnectionCenterAction.Connect,
    ConnectionCenterAction.ConnectBest -> true
    else -> false
}

class ConnectionConditionController(application: Application, private val scope: CoroutineScope, private val standardTests: Boolean = false) {
    private val context = application.applicationContext
    private val mutableState = MutableStateFlow(ConnectionCenterState())
    val state = mutableState.asStateFlow()
    private val queue = ArrayDeque<MatrixTarget>()
    private var requestId: String? = null
    private var running: MatrixTarget? = null
    private var onlyTcp = false
    private var standardRequest = false
    private var cancelled = false
    private var visible = false
    private var watchdog: Job? = null
    private var actionJob: Job? = null
    private var generation = 0L
    private val receiver = object : BroadcastReceiver() {
        override fun onReceive(context: Context?, intent: Intent?) {
            if (intent == null || requestId == null || intent.getStringExtra(MessageHelper.EXTRA_REQUEST_ID) != requestId) return
            val target = running ?: return
            val result = when (intent.getIntExtra("key", 0)) {
                AppConfig.MSG_CONNECTION_LAB_RESULT -> intent.serializable<ConnectionLabResult>("content")
                AppConfig.MSG_MEASURE_CONFIG_SUCCESS -> {
                    val ping = intent.serializable<RealPingResult>("content") ?: return
                    if (ping.guid != target.nodeId) return
                    ConnectionLabResult(target.nodeId, target.strategyId,
                        if (ping.delayMillis >= 0) ConnectionTestStatus.PASS else ConnectionTestStatus.FAIL,
                        if (onlyTcp) "tcp" else "egress",
                        reason = if (ping.delayMillis >= 0) "" else this@ConnectionConditionController.context.getString(R.string.v2_real_test_failed),
                        evidence = (if (onlyTcp) "tcp_delay_ms=" else "egress_delay_ms=") + ping.delayMillis)
                }
                AppConfig.MSG_MEASURE_CONFIG_CANCEL -> {
                    cancelled = true
                    queue.clear()
                    ConnectionLabResult(target.nodeId, target.strategyId, ConnectionTestStatus.CANCELLED, "cancelled")
                }
                else -> null
            } ?: return
            if (result.nodeId != target.nodeId || result.strategyId != target.strategyId) return
            requestId = null
            watchdog?.cancel()
            running = null
            val completedGeneration = generation
            scope.launch {
                withContext(Dispatchers.IO) {
                    MmkvManager.encodeSettings(recordKey(target), JsonUtil.toJson(MatrixRecord(target, result)))
                }
                if (generation != completedGeneration) return@launch
                reload()
                if (generation == completedGeneration) next()
            }
        }
    }

    init {
        ContextCompat.registerReceiver(context, receiver, IntentFilter(AppConfig.BROADCAST_ACTION_ACTIVITY), Utils.receiverFlags())
        scope.launch {
            while (isActive) {
                if (visible) reload()
                delay(1_000)
            }
        }
    }

    fun setVisible(value: Boolean) { visible = value }

    private suspend fun reload() {
        val loaded = withContext(Dispatchers.IO) {
            val nodes = MmkvManager.decodeAllServerList().distinct().mapNotNull { id ->
                val profile = MmkvManager.decodeServerConfig(id) ?: return@mapNotNull null
                if (profile.configType in setOf(EConfigType.POLICYGROUP, EConfigType.PROXYCHAIN)) return@mapNotNull null
                val conditions = ConnectionStrategyManager.getCompatibleStrategies(profile).map { strategy ->
                    val target = MatrixTarget(id, strategy.id, identity(profile, strategy))
                    val record = MmkvManager.decodeSettingsString(recordKey(target))?.let {
                        JsonUtil.fromJsonSafe(it, MatrixRecord::class.java)
                    }
                    MatrixCondition(target, strategy, record?.takeIf { it.target == target }?.result)
                }
                MatrixNode(id, ProfilePresentation.name(profile), profile.configType == EConfigType.SLIPNET, conditions,
                    ConnectionStrategyManager.getPreferredStrategyId(id, profile))
            }
            Triple(nodes, ConnectionRouteState.currentRoute(), MmkvManager.getSelectServer())
        }
        mutableState.update { it.copy(nodes = loaded.first, live = loaded.second, selectedNodeId = loaded.third, loading = false) }
    }

    private fun cancelTests() {
        generation++
        cancelled = true
        queue.clear()
        watchdog?.cancel()
        requestId?.let(::cancelRequest)
        requestId = null
        running = null
        actionJob?.cancel()
        mutableState.update { it.copy(busy = false, testing = false, connectGuid = null) }
    }

    fun dispatch(action: ConnectionCenterAction) {
        if (action == ConnectionCenterAction.Cancel || action == ConnectionCenterAction.Stop) {
            cancelTests()
            if (action == ConnectionCenterAction.Stop) LauncherManager.stopService(context)
            return
        }
        if (interruptsConditionTests(action)) cancelTests()
        else if (state.value.busy || state.value.connectGuid != null) return
        cancelled = false
        mutableState.update { it.copy(busy = true, notice = null) }
        actionJob = scope.launch {
            runCatching {
                when (action) {
                    ConnectionCenterAction.TestAll, is ConnectionCenterAction.TestNodes -> {
                        onlyTcp = action is ConnectionCenterAction.TestNodes && action.onlyTcp
                        reload()
                        if (cancelled) { mutableState.update { it.copy(busy = false, testing = false) }; return@launch }
                        queue.addAll(state.value.nodes.filter { action !is ConnectionCenterAction.TestNodes || it.id in action.nodeIds }
                            .flatMap { it.conditions }.map { it.target })
                        mutableState.update { it.copy(busy = queue.isNotEmpty(), testing = queue.isNotEmpty(), notice = null) }
                        next()
                    }
                    is ConnectionCenterAction.Test -> {
                        onlyTcp = false
                        queue.add(action.target)
                        mutableState.update { it.copy(busy = true, testing = true, notice = null) }
                        next()
                    }
                    is ConnectionCenterAction.Connect -> connect(action.target)
                    is ConnectionCenterAction.Select -> connect(action.target, selectOnly = true)
                    ConnectionCenterAction.ConnectBest -> {
                        reload()
                        connect(requireNotNull(MatrixRanking.best(state.value.nodes)).target)
                    }
                    else -> Unit
                }
            }.onFailure {
                if (it is CancellationException) throw it
                mutableState.update { state -> state.copy(busy = false, testing = false, notice = R.string.parity_invalid_input) }
            }
        }
    }

    private suspend fun next() {
        if (cancelled || queue.isEmpty()) {
            mutableState.update { it.copy(busy = false, testing = false) }
            return
        }
        val target = queue.removeFirst()
        if (!withContext(Dispatchers.IO) { isCurrent(target) }) { next(); return }
        running = target
        requestId = UUID.randomUUID().toString()
        standardRequest = standardTests && (onlyTcp ||
            (ConnectionStrategyManager.isDirectStrategy(target.strategyId) && state.value.live?.requiresZapret2 != true))
        MessageHelper.sendMsg2TestService(context, TestServiceMessage(
            if (standardRequest) AppConfig.MSG_MEASURE_CONFIG_START else AppConfig.MSG_CONNECTION_LAB_START,
            serverGuids = listOf(target.nodeId), strategyId = target.strategyId, onlyTcp = onlyTcp,
            standardLatency = standardTests), requestId!!)
        watchdog?.cancel()
        val expected = requestId
        watchdog = scope.launch {
            delay(60_000)
            if (requestId == expected) {
                queue.clear()
                cancelled = true
                cancelRequest(expected!!)
                requestId = null
                running = null
                mutableState.update { it.copy(busy = false, testing = false, notice = R.string.parity_invalid_input) }
            }
        }
    }

    private suspend fun connect(target: MatrixTarget, selectOnly: Boolean = false) {
        withContext(Dispatchers.IO) {
            check(isCurrent(target))
            val profile = requireNotNull(MmkvManager.decodeServerConfig(target.nodeId))
            check(ConnectionStrategyManager.setPreferredStrategyId(target.nodeId, profile, target.strategyId))
            MmkvManager.setSelectServer(target.nodeId)
        }
        if (!cancelled) {
            reload()
            if (selectOnly) LauncherManager.restartService(context)
            mutableState.update { it.copy(connectGuid = if (selectOnly) null else target.nodeId, busy = false) }
        }
        else mutableState.update { it.copy(busy = false, testing = false) }
    }

    private fun isCurrent(target: MatrixTarget): Boolean {
        val profile = MmkvManager.decodeServerConfig(target.nodeId) ?: return false
        val strategy = ConnectionStrategyManager.getCompatibleStrategies(profile).find { it.id == target.strategyId } ?: return false
        return identity(profile, strategy) == target.identity
    }

    private fun identity(profile: com.v2ray.ang.dto.entities.ProfileItem, strategy: ConnectionStrategyItem) =
        PrivateDefaultRuntimePolicy.functionalIdentity(profile) + ":" + strategy.id + ":" + JsonUtil.toJson(strategy.zapretProfile)

    private fun recordKey(target: MatrixTarget) = "v2app.matrix.result.${target.nodeId}.${target.strategyId}"

    private fun cancelRequest(id: String) {
        MessageHelper.sendMsg2TestService(context, TestServiceMessage(
            if (standardRequest) AppConfig.MSG_MEASURE_CONFIG_CANCEL else AppConfig.MSG_CONNECTION_LAB_CANCEL), id)
    }

    fun close() {
        cancelTests()
        context.unregisterReceiver(receiver)
    }
}


class ConnectionCenterViewModel(application: Application) : AndroidViewModel(application) {
    private val controller = ConnectionConditionController(application, viewModelScope)
    val state = controller.state
    fun setVisible(value: Boolean) = controller.setVisible(value)
    fun dispatch(action: ConnectionCenterAction) = controller.dispatch(action)
    override fun onCleared() { controller.close(); super.onCleared() }
}
