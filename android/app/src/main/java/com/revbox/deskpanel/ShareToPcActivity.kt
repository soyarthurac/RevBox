package com.revbox.deskpanel

import android.app.Activity
import android.app.AlertDialog
import android.content.Intent
import android.content.res.Configuration
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.os.Parcelable
import android.widget.Toast
import org.json.JSONObject

/**
 * "RevBox: send to the computer" in the Share sheet (the Files widget): photos, videos and any other files, sent straight
 * to the paired computer over the cable or the Wi-Fi (PhoneFiles). See-through, with a small confirmation that names what
 * will be sent and a Send button that only works after [BridgeClip.CONFIRM_DELAY_MS]: any app can start this activity with
 * any file, so nothing leaves the phone until the owner has seen it and tapped Send. The window stays, showing how far it
 * is, until the last file is sent: the right to read a shared file ends with the activity that was given it.
 */
class ShareToPcActivity : Activity() {
    private var dialog: AlertDialog? = null
    private val main = Handler(Looper.getMainLooper())
    private var enableSend: Runnable? = null
    @Volatile private var sending = false

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        // exported: extras that cannot be read (a Parcelable class this app does not have) count as nothing to send
        val uris = try { streams(intent) } catch (_: RuntimeException) { emptyList() }
        if (uris.isEmpty()) {
            Toast.makeText(applicationContext, R.string.files_nothing, Toast.LENGTH_SHORT).show()
            finish()
            return
        }
        val names = uris.take(3).joinToString("\n") { "• " + PhoneFiles.describe(this, it).name }
        val more = if (uris.size > 3) "\n" + getString(R.string.files_share_more, uris.size - 3) else ""
        val night = resources.configuration.uiMode and Configuration.UI_MODE_NIGHT_MASK == Configuration.UI_MODE_NIGHT_YES
        val theme = if (night) android.R.style.Theme_Material_Dialog_Alert else android.R.style.Theme_Material_Light_Dialog_Alert
        dialog = AlertDialog.Builder(this, theme)
            .setTitle(getString(R.string.files_share_title))
            .setMessage(names + more)
            .setPositiveButton(getString(R.string.files_share_send), null) // set below, so the dialog stays while sending
            .setNegativeButton(getString(R.string.pair_negative), null)
            .setOnDismissListener { if (!sending) finish() }
            .show()
            .apply {
                listOf(AlertDialog.BUTTON_POSITIVE, AlertDialog.BUTTON_NEGATIVE).forEach { getButton(it)?.isAllCaps = false }
                window?.decorView?.filterTouchesWhenObscured = true
                getButton(AlertDialog.BUTTON_POSITIVE)?.let { send ->
                    send.isEnabled = false
                    enableSend = Runnable { send.isEnabled = true }.also { main.postDelayed(it, BridgeClip.CONFIRM_DELAY_MS) }
                    send.setOnClickListener { start(this, uris) }
                }
            }
    }

    private fun start(d: AlertDialog, uris: List<Uri>) {
        if (sending) return
        sending = true
        d.setCancelable(false)
        d.getButton(AlertDialog.BUTTON_POSITIVE)?.isEnabled = false
        d.getButton(AlertDialog.BUTTON_NEGATIVE)?.isEnabled = false
        d.setMessage(getString(R.string.files_share_sending))
        val app = applicationContext
        val link = AgentLink(app)
        var sent = 0
        var lastError: String? = null
        PhoneFiles.sendAll(this, link, uris, { json ->
            val p = try { JSONObject(json) } catch (_: Exception) { return@sendAll }
            when (p.optString("state")) {
                "done" -> sent++
                "error" -> lastError = p.optString("error")
                else -> {
                    val size = p.optLong("size")
                    val pct = if (size > 0) (p.optLong("done") * 100 / size).toInt() else 0
                    main.post { if (!isFinishing) d.setMessage(getString(R.string.files_share_progress, p.optString("name"), pct)) }
                }
            }
        }) {
            link.close()
            main.post {
                val text = if (lastError == null) getString(R.string.files_share_done, sent) else lastError!!
                Toast.makeText(app, text, if (lastError == null) Toast.LENGTH_SHORT else Toast.LENGTH_LONG).show()
                sending = false
                d.setOnDismissListener(null)
                d.dismiss()
                finish()
            }
        }
    }

    /** The files the Share sheet hands over: one (SEND) or several (SEND_MULTIPLE). */
    @Suppress("DEPRECATION")
    private fun streams(intent: Intent?): List<Uri> {
        if (intent == null) return emptyList()
        return when (intent.action) {
            Intent.ACTION_SEND -> listOfNotNull(
                if (Build.VERSION.SDK_INT >= 33) intent.getParcelableExtra(Intent.EXTRA_STREAM, Uri::class.java)
                else intent.getParcelableExtra<Parcelable>(Intent.EXTRA_STREAM) as? Uri)
            Intent.ACTION_SEND_MULTIPLE ->
                (if (Build.VERSION.SDK_INT >= 33) intent.getParcelableArrayListExtra(Intent.EXTRA_STREAM, Uri::class.java)
                else intent.getParcelableArrayListExtra<Parcelable>(Intent.EXTRA_STREAM)?.mapNotNull { it as? Uri })?.filterNotNull() ?: emptyList()
            else -> emptyList()
        }.filter { it.scheme == "content" && it.authority?.startsWith(BuildConfig.APPLICATION_ID) != true } // never this app's own files
    }

    override fun onDestroy() {
        enableSend?.let { main.removeCallbacks(it) }
        enableSend = null
        dialog?.setOnDismissListener(null)
        dialog?.dismiss()
        dialog = null
        super.onDestroy()
    }
}
