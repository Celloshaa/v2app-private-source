package com.v2ray.ang.bypass

import android.content.Intent
import androidx.compose.ui.input.key.Key
import androidx.compose.ui.semantics.SemanticsActions
import androidx.compose.ui.semantics.SemanticsProperties
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.test.*
import androidx.compose.ui.test.junit4.createEmptyComposeRule
import androidx.test.core.app.ActivityScenario
import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import com.v2ray.ang.dto.entities.ProfileItem
import com.v2ray.ang.enums.EConfigType
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.ui.bypass.ConnectionCenterActivity
import com.v2ray.ang.ui.main.MainActivity
import org.junit.Assert.*
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith

@RunWith(AndroidJUnit4::class)
class ConnectionCenterUiIntegrationTest {
    @get:Rule val compose = createEmptyComposeRule()
    private val context = InstrumentationRegistry.getInstrumentation().targetContext

    @Test fun mainScreenOpensWindowsConditionGroupsAndExplicitSlipnetImport() {
        val id = "ci-center-ui"
        val profile = ProfileItem.create(EConfigType.VLESS).apply {
            remarks = "CI visible V2 configuration"; server = "example.com"; serverPort = "443"
            password = "22222222-2222-2222-2222-222222222222"; network = "ws"; security = "tls"
        }
        MmkvManager.encodeServerConfig(id, profile)
        try {
            ActivityScenario.launch<MainActivity>(Intent(context, MainActivity::class.java)).use {
                compose.waitUntil(20_000) { compose.onAllNodesWithText("Connection Center · Normal / Zapret2 / SlipNet").fetchSemanticsNodes().isNotEmpty() }
                compose.onNode(hasText("Connection Center · Normal / Zapret2 / SlipNet") and
                    SemanticsMatcher.expectValue(SemanticsProperties.Role, Role.Button)).performClick()
                compose.waitUntil(10_000) { compose.onAllNodesWithText(profile.remarks).fetchSemanticsNodes().isNotEmpty() }
                val ownCard = hasAnyAncestor(hasTestTag("connection-node-$id"))
                compose.onNode(hasText("Normal · four conditions") and ownCard).performScrollTo().assertIsDisplayed()
                ConnectionStrategyManager.directStrategyIds.forEach { strategy ->
                    compose.onNode(hasText(ConnectionStrategyManager.displayName(strategy)) and ownCard).performScrollTo().assertIsDisplayed()
                }
                listOf(Zapret2ProfileManager.TLS_GENERIC_ID, Zapret2ProfileManager.TLS_WS_ID).forEach { strategy ->
                    compose.onNode(hasText(ConnectionStrategyManager.displayName(strategy)) and ownCard).performScrollTo().assertIsDisplayed()
                }
                // Import is a first-class action, not dependent on already having a SlipNet node.
                compose.onNodeWithText("Add SlipNet").performScrollTo().performClick()
                compose.waitUntil(10_000) { compose.onAllNodesWithText("SlipNet URI").fetchSemanticsNodes().isNotEmpty() }
                compose.onNodeWithText("SlipNet URI").assertIsDisplayed()
                compose.onNodeWithText("Scan resolver").performScrollTo().assertIsDisplayed()
            }
        } finally { MmkvManager.removeServer(id) }
    }

    @Test fun matrixSurvivesRecreationAndKeyboardCanOpenSlipnetWithoutLeakingUri() {
        val id = "ci-center-slipnet"
        MmkvManager.encodeServerConfig(id, ProfileItem.create(EConfigType.SLIPNET).apply {
            server = "slipnet-enc://private-ci-profile"; remarks = "slipnet-enc://private-ci-profile"
        })
        try {
            ActivityScenario.launch<ConnectionCenterActivity>(Intent(context, ConnectionCenterActivity::class.java)).use { scenario ->
                compose.waitUntil(10_000) { compose.onAllNodesWithText("SlipNet · Native").fetchSemanticsNodes().isNotEmpty() }
                compose.onAllNodesWithText("private-ci-profile", substring = true).assertCountEquals(0)
                scenario.recreate()
                compose.waitUntil(10_000) { compose.onAllNodesWithText("SlipNet · Native").fetchSemanticsNodes().isNotEmpty() }
                compose.onNodeWithText("Add SlipNet").performScrollTo()
                InstrumentationRegistry.getInstrumentation().setInTouchMode(false)
                compose.onNodeWithText("Add SlipNet").performSemanticsAction(SemanticsActions.RequestFocus) { it() }
                compose.onNodeWithText("Add SlipNet").assertIsFocused().performKeyInput { pressKey(Key.Enter) }
                compose.waitUntil(10_000) { compose.onAllNodesWithText("SlipNet URI").fetchSemanticsNodes().isNotEmpty() }
            }
        } finally { MmkvManager.removeServer(id) }
    }
}
