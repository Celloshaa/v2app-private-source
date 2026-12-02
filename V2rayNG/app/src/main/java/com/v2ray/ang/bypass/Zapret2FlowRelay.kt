package com.v2ray.ang.bypass

import com.v2ray.ang.AppConfig
import com.v2ray.ang.dto.entities.ProfileItem
import java.io.Closeable
import java.net.Inet4Address
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.ServerSocket
import java.net.Socket
import kotlin.concurrent.thread

/**
 * One-flow loopback relay used only by isolated Zapret2 Smart Test.
 *
 * The outbound socket is bound before nfqws2/NFQUEUE setup, so its source port is
 * actually owned instead of being discovered and released.
 */
class Zapret2FlowRelay private constructor(
    private val listener: ServerSocket,
    private val outbound: Socket,
    private val target: InetSocketAddress,
) : Closeable {
    val listenPort: Int get() = listener.localPort
    val ownedSourcePort: Int get() = outbound.localPort

    @Volatile
    private var closed = false
    private var accepted: Socket? = null

    fun start() {
        thread(name = "V2App-Zapret2-Relay", isDaemon = true) {
            try {
                val inbound = listener.accept()
                accepted = inbound
                if (closed) return@thread
                outbound.connect(target, CONNECT_TIMEOUT_MS)

                val upstream = thread(name = "V2App-Zapret2-Relay-Up", isDaemon = true) {
                    runCatching {
                        inbound.getInputStream().use { input ->
                            outbound.getOutputStream().use { output -> input.copyTo(output) }
                        }
                    }
                    runCatching { outbound.shutdownOutput() }
                }
                val downstream = thread(name = "V2App-Zapret2-Relay-Down", isDaemon = true) {
                    runCatching {
                        outbound.getInputStream().use { input ->
                            inbound.getOutputStream().use { output -> input.copyTo(output) }
                        }
                    }
                    runCatching { inbound.shutdownOutput() }
                }
                upstream.join()
                downstream.join()
            } catch (_: Exception) {
                // The owning Smart Test reports the actual measurement failure.
            } finally {
                close()
            }
        }
    }

    override fun close() {
        if (closed) return
        closed = true
        runCatching { accepted?.close() }
        runCatching { outbound.close() }
        runCatching { listener.close() }
    }

    companion object {
        private const val CONNECT_TIMEOUT_MS = 5000

        fun reserve(source: ProfileItem): Zapret2FlowRelay {
            val port = source.serverPort?.toIntOrNull()
                ?: error("Zapret2 relay requires a valid node port.")
            require(port in 1..65535) { "Zapret2 relay requires a valid node port." }
            val server = source.server?.takeIf { it.isNotBlank() }
                ?: error("Zapret2 relay requires a node address.")
            val targetAddress = InetAddress.getAllByName(server)
                .firstOrNull { it is Inet4Address }
                ?: error("Zapret2 relay requires an IPv4 target.")

            val listener = ServerSocket().apply {
                reuseAddress = false
                bind(InetSocketAddress(InetAddress.getByName(AppConfig.LOOPBACK), 0), 1)
            }
            val outbound = Socket().apply {
                reuseAddress = false
                bind(InetSocketAddress(InetAddress.getByName("0.0.0.0"), 0))
            }
            return Zapret2FlowRelay(
                listener = listener,
                outbound = outbound,
                target = InetSocketAddress(targetAddress, port),
            )
        }

        fun buildRelayProfile(source: ProfileItem, relayPort: Int): ProfileItem {
            require(relayPort in 1..65535)
            val originalAddress = source.server.orEmpty()
            val originalIsDomain = originalAddress.isNotBlank() &&
                runCatching { InetAddress.getByName(originalAddress).hostAddress == originalAddress }.getOrDefault(false).not()

            return source.copy().apply {
                if (originalIsDomain) {
                    val streamSecurity = security.orEmpty()
                    if ((streamSecurity.equals("tls", true) || streamSecurity.equals("reality", true)) && sni.isNullOrBlank()) {
                        sni = originalAddress
                    }
                    when (network?.lowercase()) {
                        "ws", "httpupgrade", "xhttp" -> if (host.isNullOrBlank()) host = originalAddress
                        "grpc" -> if (authority.isNullOrBlank()) authority = originalAddress
                    }
                }
                server = AppConfig.LOOPBACK
                serverPort = relayPort.toString()
            }
        }
    }
}
