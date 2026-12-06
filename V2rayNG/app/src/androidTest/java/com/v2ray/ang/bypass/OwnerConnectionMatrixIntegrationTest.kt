package com.v2ray.ang.bypass

import androidx.test.ext.junit.runners.AndroidJUnit4
import androidx.test.platform.app.InstrumentationRegistry
import com.v2ray.ang.AppConfig
import com.v2ray.ang.handler.AngConfigManager
import com.v2ray.ang.handler.MmkvManager
import com.v2ray.ang.root.RootManager
import com.v2ray.ang.core.LauncherManager
import com.v2ray.ang.dto.entities.RulesetItem
import kotlinx.coroutines.runBlocking
import org.junit.Assert.*
import org.junit.Test
import org.junit.runner.RunWith
import java.io.File

/** Optional owner-authorized live endpoint report; never packaged in the release APK. */
@RunWith(AndroidJUnit4::class)
class OwnerConnectionMatrixIntegrationTest {
    @Test fun reportOwnerConfigurationsAcrossWindowsConditions() = runBlocking {
        val instrumentation = InstrumentationRegistry.getInstrumentation()
        val context = instrumentation.targetContext
        val text = runCatching { instrumentation.context.assets.open("owner-profiles.txt").bufferedReader().use { it.readText() } }.getOrNull()
            ?: return@runBlocking
        assertTrue("Owner matrix requires actual app root", RootManager.isRootAvailable(true))
        val before = MmkvManager.getSelectServer()
        val route = ConnectionRouteState.currentRoute()
        val group = "ci-owner-matrix"
        val rows = mutableListOf<String>()
        try {
            val imported = AngConfigManager.importBatchConfig(text, group, true)
            assertEquals("All owner-supplied profiles import", text.lineSequence().count { it.isNotBlank() }, imported.first)
            MmkvManager.setSelectServer(before.orEmpty())
            MmkvManager.encodeRoutingRulesets(mutableListOf(RulesetItem(id = "ci-disabled", enabled = false)))
            MmkvManager.encodeSettings(AppConfig.PREF_DELAY_TEST_URL, "https://www.gstatic.com/generate_204")
            MmkvManager.decodeServerList(group).forEachIndexed { index, id ->
                val profile = requireNotNull(MmkvManager.decodeServerConfig(id))
                val strategies = ConnectionStrategyManager.getCompatibleStrategies(profile)
                assertEquals("Owner VLESS has all four Normal variants", 4, strategies.count { it.isDirect })
                assertEquals("Owner VLESS has both Windows Zapret variants", 2, strategies.count { Zapret2ProfileManager.isBuiltIn(it.id) })
                strategies.forEach { strategy ->
                    val result = ConnectionLabManager.test(context, id, strategy.id)
                    assertEquals("Smart Test must not change selection", before.orEmpty(), MmkvManager.getSelectServer().orEmpty())
                    assertEquals("Smart Test must not change live route", route, ConnectionRouteState.currentRoute())
                    rows += "${ProfilePresentation.name(profile)}\t${strategy.name}\t${result.status}\t${result.stage}\t${result.elapsedMillis}\t${result.evidence}"
                }
            }
            File(context.filesDir, "owner-matrix.tsv").writeText("Profile\tCondition\tStatus\tStage\tElapsedMs\tEvidence\n" + rows.joinToString("\n"))
            assertTrue("Every requested condition has an explicit result", rows.isNotEmpty())
        } finally {
            MmkvManager.removeServerViaSubid(group)
            before?.let { MmkvManager.setSelectServer(it) }
        }
    }
}
