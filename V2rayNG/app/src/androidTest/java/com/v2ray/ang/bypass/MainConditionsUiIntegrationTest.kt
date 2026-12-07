package com.v2ray.ang.bypass

import android.content.Intent
import androidx.compose.ui.input.key.Key
import androidx.compose.ui.semantics.SemanticsActions
import androidx.compose.ui.test.*
import androidx.compose.ui.test.junit4.createEmptyComposeRule
import androidx.test.core.app.ActivityScenario
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import com.v2ray.ang.R
import com.v2ray.ang.AppConfig
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.dto.entities.SubscriptionItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.ui.bypass.MatrixRecord
import com.v2ray.ang.ui.main.MainActivity
import com.v2ray.ang.util.JsonUtil
import org.junit.Assert.*
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith

@RunWith(AndroidJUnit4::class)
class MainConditionsUiIntegrationTest {
    @get:Rule val compose = createEmptyComposeRule()
    private val context = InstrumentationRegistry.getInstrumentation().targetContext

    private fun seed(group: String, id: String, profile: ProfileItem) {
        MmkvManager.encodeSubscription(group, SubscriptionItem(remarks = "CI main conditions"))
        profile.subscriptionId = group
        MmkvManager.encodeServerConfig(id, profile)
        MmkvManager.encodeSettings(AppConfig.CACHE_SUBSCRIPTION_ID, group)
    }

    @Test fun mainRowsSelectExactVariantsWithTouchKeyboardDpadAndRecreation() {
        val group = "ci-main-select"
        val id = "ci-main-variants"
        val previousGroup = MmkvManager.decodeSettingsString(AppConfig.CACHE_SUBSCRIPTION_ID).orEmpty()
        val profile = ProfileItem.create(EConfigType.VLESS).apply {
            remarks = "CI ordinary connection variants"; server = "example.com"; serverPort = "443"
            password = "22222222-2222-2222-2222-222222222222"; network = "ws"; security = "tls"
        }
        seed(group, id, profile)
        try {
            ActivityScenario.launch<MainActivity>(Intent(context, MainActivity::class.java)).use { scenario ->
                val zapret = "main-condition-$id-${Zapret2ProfileManager.TLS_GENERIC_ID}"
                compose.waitUntil(20_000) { compose.onAllNodesWithTag(zapret).fetchSemanticsNodes().isNotEmpty() }
                compose.onNodeWithTag(zapret).performScrollTo().performClick()
                compose.waitUntil(10_000) { MmkvManager.getSelectServer() == id &&
                    ConnectionStrategyManager.getPreferredStrategyId(id, profile) == Zapret2ProfileManager.TLS_GENERIC_ID }
                compose.onNodeWithTag(zapret).assertIsSelected()
                val direct = ConnectionStrategyManager.directStrategyIds.last()
                val directTag = "main-condition-$id-$direct"
                compose.onNodeWithTag(directTag).performScrollTo()
                InstrumentationRegistry.getInstrumentation().setInTouchMode(false)
                compose.onNodeWithTag(directTag).performSemanticsAction(SemanticsActions.RequestFocus) { it() }
                compose.waitUntil(10_000) { compose.onAllNodes(isFocused() and hasTestTag(directTag)).fetchSemanticsNodes().isNotEmpty() }
                compose.onNodeWithTag(directTag).assertIsFocused().performKeyInput { pressKey(Key.Enter) }
                compose.waitUntil(10_000) { ConnectionStrategyManager.getPreferredStrategyId(id, profile) == direct }
                scenario.recreate()
                compose.waitUntil(20_000) { compose.onAllNodesWithTag(directTag).fetchSemanticsNodes().isNotEmpty() }
                compose.onNodeWithTag(directTag).performScrollTo().assertIsSelected()
                compose.onNodeWithTag(zapret).performScrollTo()
                compose.onNodeWithTag(zapret).performSemanticsAction(SemanticsActions.RequestFocus) { it() }
                compose.onNodeWithTag(zapret).performKeyInput { pressKey(Key.DirectionCenter) }
                compose.waitUntil(10_000) { ConnectionStrategyManager.getPreferredStrategyId(id, profile) == Zapret2ProfileManager.TLS_GENERIC_ID }
            }
        } finally {
            MmkvManager.removeSubscription(group)
            MmkvManager.encodeSettings(AppConfig.CACHE_SUBSCRIPTION_ID, previousGroup)
        }
    }

    @Test fun plusMenuOffersSlipnetAsANormalProfileFamily() {
        ActivityScenario.launch<MainActivity>(Intent(context, MainActivity::class.java)).use {
            compose.onNodeWithContentDescription(context.getString(R.string.acc_add)).performClick()
            compose.onAllNodesWithText(context.getString(R.string.v2_add_slipnet)).onLast().assertIsDisplayed().performClick()
            compose.waitUntil(10_000) { compose.onAllNodesWithText("SlipNet URI").fetchSemanticsNodes().isNotEmpty() }
            compose.onNodeWithText("SlipNet URI").assertIsDisplayed()
        }
    }

    @Test fun mainTestAllMeasuresEachNormalRowWithoutChangingSelection() {
        val group = "ci-main-delay"
        val id = "ci-main-delay-node"
        val previousGroup = MmkvManager.decodeSettingsString(AppConfig.CACHE_SUBSCRIPTION_ID).orEmpty()
        val previousUrl = MmkvManager.decodeSettingsString(AppConfig.PREF_DELAY_TEST_URL).orEmpty()
        RootedParityIntegrationTest.HttpFixture().use { http ->
            val profile = ProfileItem.create(EConfigType.CUSTOM).apply { remarks = "CI real delay" }
            seed(group, id, profile)
            MmkvManager.encodeServerRaw(id, """{"outbounds":[{"protocol":"freedom"}]}""")
            MmkvManager.encodeSettings(AppConfig.PREF_DELAY_TEST_URL, "http://127.0.0.1:${http.port}/generate_204")
            val bad = "$id-invalid"
            MmkvManager.encodeServerConfig(bad, ProfileItem.create(EConfigType.CUSTOM).apply {
                remarks = "CI invalid configuration"; subscriptionId = group
            })
            MmkvManager.encodeServerRaw(bad, """{"outbounds":[{"protocol":"not-a-protocol"}]}""")
            MmkvManager.setSelectServer(id)
            val strategy = ConnectionStrategyManager.getPreferredStrategyId(id, profile)
            try {
                ActivityScenario.launch<MainActivity>(Intent(context, MainActivity::class.java)).use {
                    compose.waitUntil(20_000) { compose.onAllNodesWithTag("main-conditions-$id").fetchSemanticsNodes().isNotEmpty() }
                    compose.onNodeWithContentDescription(context.getString(R.string.acc_more)).performClick()
                    compose.onNodeWithText(context.getString(R.string.title_real_ping_all_server)).performScrollTo().performClick()
                    compose.waitUntil(60_000) {
                        ConnectionStrategyManager.directStrategyIds.all { condition ->
                            val record = MmkvManager.decodeSettingsString("v2app.matrix.result.$id.$condition")
                                ?.let { text -> JsonUtil.fromJsonSafe(text, MatrixRecord::class.java) }
                            record?.result?.status == ConnectionTestStatus.PASS && record?.result?.realDelayMillis != null
                        }
                    }
                    compose.waitUntil(20_000) {
                        ConnectionStrategyManager.directStrategyIds.all { condition ->
                            val record = MmkvManager.decodeSettingsString("v2app.matrix.result.$bad.$condition")
                                ?.let { text -> JsonUtil.fromJsonSafe(text, MatrixRecord::class.java) }
                            record?.result?.status == ConnectionTestStatus.FAIL && record.result.reason.isNotBlank()
                        }
                    }
                    assertEquals(id, MmkvManager.getSelectServer())
                    assertEquals(strategy, ConnectionStrategyManager.getPreferredStrategyId(id, profile))
                    assertTrue("Four real HTTP requests reached the fixture", http.completed.get() >= 4)
                }
            } finally {
                MmkvManager.removeSubscription(group)
                MmkvManager.encodeSettings(AppConfig.CACHE_SUBSCRIPTION_ID, previousGroup)
                MmkvManager.encodeSettings(AppConfig.PREF_DELAY_TEST_URL, previousUrl)
            }
        }
    }
}
