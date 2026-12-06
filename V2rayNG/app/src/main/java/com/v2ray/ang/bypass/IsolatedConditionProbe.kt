package com.v2ray.ang.bypass

import android.content.Context
import com.google.gson.JsonArray
import com.google.gson.JsonObject
import com.google.gson.JsonParser
import com.v2ray.ang.AppConfig
import com.v2ray.ang.core.CoreNativeManager
import com.v2ray.ang.handler.MmkvManager
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.delay
import libv2ray.CoreCallbackHandler
import okhttp3.OkHttpClient
import okhttp3.Request
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.Proxy
import java.net.ServerSocket
import java.net.Socket
import java.util.concurrent.TimeUnit

/** Probe an actual, request-owned SOCKS inbound so sniffing conditions are exercised too. */
object IsolatedConditionProbe {
    internal fun render(raw: String, port: Int, routeOnly: Boolean): String {
        val config = JsonParser.parseString(raw).asJsonObject
        val inbound = JsonObject().apply {
            addProperty("listen", "127.0.0.1")
            addProperty("port", port)
            addProperty("protocol", "socks")
            add("settings", JsonObject().apply { addProperty("auth", "noauth"); addProperty("udp", false) })
            add("sniffing", JsonObject().apply {
                addProperty("enabled", true)
                addProperty("routeOnly", routeOnly)
                add("destOverride", JsonArray().apply { add("http"); add("tls") })
            })
        }
        config.add("inbounds", JsonArray().apply { add(inbound) })
        return config.toString()
    }

    suspend fun measure(context: Context, raw: String, strategyId: String, url: String): Long {
        val routeOnly = if (ConnectionStrategyManager.isDirectStrategy(strategyId))
            ConnectionStrategyManager.directRouteOnly(strategyId)
        else MmkvManager.decodeSettingsBool(AppConfig.PREF_ROUTE_ONLY_ENABLED, false)
        val port = ServerSocket(0, 1, InetAddress.getByName("127.0.0.1")).use { it.localPort }
        CoreNativeManager.initCoreEnv(context)
        val controller = CoreNativeManager.newCoreController(object : CoreCallbackHandler {
            override fun startup(): Long = 0
            override fun shutdown(): Long = 0
            override fun onEmitStatus(code: Long, status: String?): Long = 0
        })
        val client = OkHttpClient.Builder().proxy(Proxy(Proxy.Type.SOCKS, InetSocketAddress("127.0.0.1", port)))
            .connectTimeout(5, TimeUnit.SECONDS).readTimeout(5, TimeUnit.SECONDS).callTimeout(5, TimeUnit.SECONDS).build()
        try {
            currentCoroutineContext().ensureActive()
            controller.startLoop(render(raw, port, routeOnly), 0)
            val deadline = System.nanoTime() + TimeUnit.SECONDS.toNanos(3)
            var ready = false
            while (!ready && System.nanoTime() < deadline) {
                currentCoroutineContext().ensureActive()
                ready = runCatching {
                    Socket().use { socket ->
                        socket.soTimeout = 300
                        socket.connect(InetSocketAddress("127.0.0.1", port), 300)
                        socket.getOutputStream().write(byteArrayOf(5, 1, 0))
                        socket.getInputStream().read() == 5 && socket.getInputStream().read() == 0
                    }
                }.getOrDefault(false)
                if (!ready) delay(50)
            }
            check(ready) { "Isolated condition SOCKS readiness failed" }
            val started = System.nanoTime()
            return client.newCall(Request.Builder().url(url).build()).execute().use { response ->
                currentCoroutineContext().ensureActive()
                if (response.code in 200..399) ((System.nanoTime() - started) / 1_000_000).coerceAtLeast(1) else -1
            }
        } finally {
            runCatching { controller.stopLoop() }
            client.connectionPool.evictAll()
            client.dispatcher.executorService.shutdown()
        }
    }
}
