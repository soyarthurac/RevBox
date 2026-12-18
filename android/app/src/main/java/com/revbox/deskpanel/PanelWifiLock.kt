package com.revbox.deskpanel

import android.content.Context
import android.net.wifi.WifiManager
import android.os.Build

/**
 * A Wi-Fi lock held only while the panel is on screen. With the screen on for hours and the phone idle, many phones
 * put the Wi-Fi radio into power saving: the live stream then stalls for seconds and the panel showed "Computer not
 * connected" while the Wi-Fi was still there. The lock asks for low latency (API 29+) or high performance (older
 * Android) and is released as soon as the panel leaves the screen, so it costs no battery in the background.
 */
internal class PanelWifiLock(context: Context) {
    private val lock: WifiManager.WifiLock? = try {
        val wifi = context.getSystemService(Context.WIFI_SERVICE) as? WifiManager
        @Suppress("DEPRECATION") // FULL_HIGH_PERF is the only mode below API 29
        val mode = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) WifiManager.WIFI_MODE_FULL_LOW_LATENCY
            else WifiManager.WIFI_MODE_FULL_HIGH_PERF
        wifi?.createWifiLock(mode, "RevBox:panel")?.apply { setReferenceCounted(false) }
    } catch (_: Exception) { null }

    fun acquire() {
        try { if (lock?.isHeld == false) lock.acquire() } catch (_: Exception) {}
    }

    fun release() {
        try { if (lock?.isHeld == true) lock.release() } catch (_: Exception) {}
    }
}
