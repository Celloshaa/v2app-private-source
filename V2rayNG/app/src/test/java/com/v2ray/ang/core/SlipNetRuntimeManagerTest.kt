package com.v2ray.ang.core

import com.v2ray.ang.AppConfig
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Test

class SlipNetRuntimeManagerTest {

    @Test
    fun connectCommandUsesFixedLoopbackBridgeAndPreservesRawUri() {
        val raw = "slipnet://opaque-payload"

        val command = SlipNetRuntimeManager.buildConnectCommand(
            binaryPath = "/native/libslipnet_exec.so",
            rawUri = raw,
        )

        assertEquals(
            listOf(
                "/native/libslipnet_exec.so",
                "--host",
                AppConfig.LOOPBACK,
                "--port",
                AppConfig.PORT_SLIPNET,
                raw,
            ),
            command,
        )
        assertEquals("10880", AppConfig.PORT_SLIPNET)
        assertEquals("10809", AppConfig.PORT_SOCKS)
    }
}
