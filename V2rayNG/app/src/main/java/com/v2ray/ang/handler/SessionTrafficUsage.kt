package com.v2ray.ang.handler

/** Accumulates the deltas returned by the core's reset-on-read traffic counters. */
internal class SessionTrafficUsage {
    var uplink: Long = 0
        private set
    var downlink: Long = 0
        private set

    fun add(up: Long, down: Long) {
        uplink += up.coerceAtLeast(0)
        downlink += down.coerceAtLeast(0)
    }
}
