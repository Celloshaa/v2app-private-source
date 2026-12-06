package com.v2ray.ang.bypass

import java.util.concurrent.atomic.AtomicLong

/** New stop/switch intent always wins over a pending candidate or its rollback. */
class RouteSwitchGuard {
    private val generation = AtomicLong()
    fun begin(): Long = generation.incrementAndGet()
    fun invalidate() { generation.incrementAndGet() }
    fun owns(token: Long): Boolean = generation.get() == token
    fun mayRestore(token: Long, expectedSelection: String?, actualSelection: String?): Boolean =
        owns(token) && expectedSelection == actualSelection
}
