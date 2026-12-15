package com.v2ray.ang.bypass

import androidx.compose.ui.test.*
import androidx.compose.ui.test.junit4.createEmptyComposeRule
import androidx.compose.ui.input.key.Key
import androidx.compose.ui.semantics.SemanticsActions
import androidx.test.core.app.ActivityScenario
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.ui.bypass.ConnectionLabActivity
import com.v2ray.ang.util.JsonUtil
import org.junit.Assert.*
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith

@RunWith(AndroidJUnit4::class)
class ConnectionLabUiIntegrationTest {
    @get:Rule val compose = createEmptyComposeRule()
    private val context = InstrumentationRegistry.getInstrumentation().targetContext

    @Test fun customFormPersistsReopensAndSupportsKeyboardActivationWithIme() {
        val nodeId = "ci-ui"
        val profile = ProfileItem.create(EConfigType.VLESS).apply {
            remarks = "CI canonical profile"; server = "example.com"; serverPort = "443"
            password = "22222222-2222-2222-2222-222222222222"; network = "ws"; security = "tls"
        }
        MmkvManager.encodeServerConfig(nodeId, profile)
        val definition = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID))
            .copy(id = "custom:zapret2:ci-ui", name = "CI keyboard custom")
        try {
            ActivityScenario.launch<ConnectionLabActivity>(ConnectionLabActivity.intent(context, nodeId)).use { scenario ->
                compose.waitUntil(10_000) { compose.onAllNodesWithText("CI canonical profile").fetchSemanticsNodes().isNotEmpty() }
                compose.onNodeWithText("Validated profile JSON").performScrollTo().performClick()
                    .performTextReplacement(JsonUtil.toJson(definition))
                // Keep IME visible while traversing to and activating the final form action.
                compose.onNodeWithText("Save profile").performScrollTo()
                InstrumentationRegistry.getInstrumentation().setInTouchMode(false)
                compose.onNodeWithText("Save profile")
                    .performSemanticsAction(SemanticsActions.RequestFocus) { it() }
                compose.onNodeWithText("Save profile").assertIsFocused()
                compose.onNodeWithText("Save profile").performKeyInput { pressKey(Key.Enter) }
                compose.waitUntil(10_000) { Zapret2ProfileManager.find(definition.id) == definition }
                scenario.recreate()
                compose.waitUntil(10_000) { compose.onAllNodesWithText(definition.name).fetchSemanticsNodes().isNotEmpty() }
                assertEquals(definition, Zapret2ProfileManager.find(definition.id))
            }
            ActivityScenario.launch<ConnectionLabActivity>(ConnectionLabActivity.intent(context, nodeId)).use {
                compose.waitUntil(10_000) { compose.onAllNodesWithText(definition.name).fetchSemanticsNodes().isNotEmpty() }
                compose.onAllNodesWithText(definition.name).onFirst().performScrollTo().performClick()
                compose.waitUntil(10_000) { ConnectionStrategyManager.getPreferredStrategyId(nodeId, profile) == definition.id }
                // D-pad activation reaches the same strategy Button action as touch.
                val builtin = requireNotNull(Zapret2ProfileManager.find(Zapret2ProfileManager.TLS_GENERIC_ID))
                compose.onNodeWithText(builtin.name).performScrollTo()
                InstrumentationRegistry.getInstrumentation().setInTouchMode(false)
                compose.onNodeWithText(builtin.name)
                    .performSemanticsAction(SemanticsActions.RequestFocus) { it() }
                compose.onNodeWithText(builtin.name).assertIsFocused()
                compose.onNodeWithText(builtin.name).performKeyInput { pressKey(Key.DirectionCenter) }
                compose.waitUntil(10_000) { ConnectionStrategyManager.getPreferredStrategyId(nodeId, profile) == builtin.id }
            }
        } finally { Zapret2ProfileManager.deleteCustom(definition.id) }
    }

    @Test fun domainBatchUiAcceptsManualListsAndExplainsProviderAwareScan() {
        val id = "ci-ui-domain-batch"
        MmkvManager.encodeServerConfig(id, ProfileItem.create(EConfigType.VLESS).apply {
            remarks = "CI domain batch"
            server = "203.0.113.10"
            serverPort = "443"
            password = "33333333-3333-3333-3333-333333333333"
            network = "ws"
            security = "tls"
        })
        ActivityScenario.launch<ConnectionLabActivity>(ConnectionLabActivity.intent(context, id)).use {
            compose.waitUntil(10_000) {
                compose.onAllNodesWithText("CI domain batch").fetchSemanticsNodes().isNotEmpty()
            }
            compose.onNodeWithText("Domains (comma / newline separated)")
                .performScrollTo()
                .performTextReplacement("one.example.com,\ntwo.example.com")
            compose.onNodeWithText("Automatic provider-aware discovery").performScrollTo().assertExists()
            compose.onNodeWithText("Provider: Not identified", substring = true).performScrollTo().assertExists()
            compose.onNodeWithText("Scan candidates").performScrollTo().assertIsEnabled()
        }
    }

    @Test fun invalidInputAndSlipnetMaskingSurviveRecreation() {
        val id = "ci-ui-slipnet"
        MmkvManager.encodeServerConfig(id, ProfileItem.create(EConfigType.SLIPNET).apply {
            server = "slipnet-enc://sensitive-fixture"; remarks = "slipnet-enc://sensitive-fixture"
        })
        ActivityScenario.launch<ConnectionLabActivity>(ConnectionLabActivity.intent(context, id)).use { scenario ->
            compose.waitUntil(10_000) { compose.onAllNodesWithText("SlipNet", substring = false).fetchSemanticsNodes().isNotEmpty() }
            compose.onAllNodesWithText("sensitive-fixture", substring = true).assertCountEquals(0)
            compose.onNodeWithText("Validated profile JSON").performScrollTo().performTextReplacement("{}")
            compose.onNodeWithText("Save profile").performScrollTo().performClick()
            compose.waitUntil(10_000) { compose.onAllNodesWithText("Unable to apply this input.", substring = true).fetchSemanticsNodes().isNotEmpty() }
            scenario.recreate()
            compose.onAllNodesWithText("sensitive-fixture", substring = true).assertCountEquals(0)
        }
    }
}
