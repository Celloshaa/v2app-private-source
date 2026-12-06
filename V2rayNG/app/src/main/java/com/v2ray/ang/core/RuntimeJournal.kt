package com.v2ray.ang.core

import android.content.Context
import android.os.Process
import com.v2ray.ang.handler.SettingsManager
import com.v2ray.ang.util.JsonUtil
import java.io.File
import java.io.FileOutputStream
import java.io.RandomAccessFile

/** Bounded, fsynced, cross-process lifecycle evidence. Never accepts raw URI/config/error text. */
object RuntimeJournal {
    private const val MAX_BYTES = 64 * 1024
    @Synchronized
    fun record(context: Context, phase: String, nodeId: String = "", strategyId: String = "") {
        runCatching {
            val file = File(context.filesDir, "v2app-runtime-events.jsonl")
            RandomAccessFile(File(context.filesDir, "v2app-runtime-events.lock"), "rw").use { lock ->
                lock.channel.lock().use {
                    if (file.length() >= MAX_BYTES) {
                        val backup = File(context.filesDir, "v2app-runtime-events.previous.jsonl")
                        backup.delete()
                        check(file.renameTo(backup))
                    }
                    val entry = mapOf("time_ms" to System.currentTimeMillis(), "pid" to Process.myPid(),
                        "phase" to phase.take(64), "node_id" to nodeId.take(128), "strategy_id" to strategyId.take(128),
                        "mode" to if (SettingsManager.isRootMode()) "root" else if (SettingsManager.isVpnMode()) "vpn" else "proxy")
                    FileOutputStream(file, true).use { output ->
                        output.write((JsonUtil.toJson(entry) + "\n").toByteArray())
                        output.fd.sync()
                    }
                }
            }
        }.onFailure { android.util.Log.e("V2App", "Lifecycle journal write failed", it) }
    }
}
