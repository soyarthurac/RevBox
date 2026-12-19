package com.revbox.deskpanel

import android.content.ContentValues
import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Build
import android.os.Environment
import android.provider.MediaStore
import android.provider.OpenableColumns
import android.util.Log
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.io.InputStream
import java.net.URLEncoder
import java.util.UUID

/**
 * The Files widget's side on the phone (FileTransfer.cs on the computer):
 *  - [send]: a file the owner picked (camera, gallery, file picker, the Share sheet) goes to the computer in pieces of
 *    [CHUNK], each at the offset the computer has so far, so a dropped connection goes on where it stopped. A WebView keeps
 *    a request's body to itself, so the app sends them, and reports how far it is as JSON for the panel.
 *  - [save]: a file the computer offers is fetched by its id and saved in Downloads/RevBox (Android 10+, through the
 *    media store: no permission), or in the app's own Downloads folder on older phones, where [PhoneFilesProvider] lets
 *    another app open it.
 *  - [open]: a saved file is opened with the app the phone has for its type.
 * Nothing is logged but the sizes; the names and the bytes stay between the phone and the computer.
 */
internal object PhoneFiles {
    const val CHUNK = 4 * 1024 * 1024
    private const val PREFS = "phone_files"
    private const val SAVED = "saved"
    private const val MAX_SAVED = 60
    private const val UPLOAD_TIMEOUT = 120_000
    private const val DOWNLOAD_TIMEOUT = 120_000

    class Picked(val uri: Uri, val name: String, val size: Long)

    /** The file's display name and size as its provider gives them (size -1 when unknown). */
    fun describe(context: Context, uri: Uri): Picked {
        var name: String? = null
        var size = -1L
        try {
            context.contentResolver.query(uri, arrayOf(OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE), null, null, null)?.use { c ->
                if (c.moveToFirst()) {
                    val n = c.getColumnIndex(OpenableColumns.DISPLAY_NAME)
                    val s = c.getColumnIndex(OpenableColumns.SIZE)
                    if (n >= 0 && !c.isNull(n)) name = c.getString(n)
                    if (s >= 0 && !c.isNull(s)) size = c.getLong(s)
                }
            }
        } catch (_: Exception) { /* a provider that cannot be asked: the name from the path, the size by reading */ }
        if (name.isNullOrBlank()) name = uri.lastPathSegment?.substringAfterLast('/')
        if (name.isNullOrBlank()) name = "file"
        if (size < 0) size = try {
            context.contentResolver.openAssetFileDescriptor(uri, "r")?.use { it.length } ?: -1L
        } catch (_: Exception) { -1L }
        return Picked(uri, name!!, size)
    }

    private fun progress(id: String, name: String, size: Long, done: Long, state: String, error: String? = null): String =
        JSONObject().put("id", id).put("name", name).put("size", size).put("done", done).put("state", state)
            .apply { if (error != null) put("error", error) }.toString()

    private fun enc(s: String) = URLEncoder.encode(s, "UTF-8")

    /** Reads up to [buffer]'s size from [input] (fewer only at its end). */
    private fun fill(input: InputStream, buffer: ByteArray): Int {
        var n = 0
        while (n < buffer.size) {
            val r = input.read(buffer, n, buffer.size - n)
            if (r < 0) break
            n += r
        }
        return n
    }

    private fun skipTo(input: InputStream, offset: Long) {
        var left = offset
        val scratch = ByteArray(64 * 1024)
        while (left > 0) {
            val r = input.read(scratch, 0, minOf(scratch.size.toLong(), left).toInt())
            if (r < 0) break
            left -= r
        }
    }

    /**
     * Sends one picked file to the computer, piece by piece; [report] gets the progress JSON (state "part", then "done" or
     * "error" with the computer's reason). Runs on the calling thread: call it from a background one.
     */
    fun send(context: Context, link: AgentLink, picked: Picked, report: (String) -> Unit) {
        val id = UUID.randomUUID().toString().replace("-", "")
        val name = picked.name
        var total = picked.size
        if (total < 0) {
            // a provider that does not say: count once (a cloud file the picker gives is read twice)
            total = try { context.contentResolver.openInputStream(picked.uri)?.use { s -> var c = 0L; val b = ByteArray(64 * 1024); while (true) { val r = s.read(b); if (r < 0) break; c += r }; c } ?: 0L } catch (_: Exception) { 0L }
        }
        var done = 0L
        report(progress(id, name, total, 0, "part"))
        var input: InputStream? = null
        try {
            input = context.contentResolver.openInputStream(picked.uri) ?: throw IllegalStateException("unreadable")
            val buffer = ByteArray(CHUNK)
            var attempts = 0
            while (true) {
                val n = if (total == 0L) 0 else fill(input!!, buffer)
                val piece = if (n == buffer.size) buffer else buffer.copyOf(n)
                val path = "/api/files/upload?id=$id&name=${enc(name)}&offset=$done&total=$total"
                val reply = try {
                    link.request("POST", path, piece, "application/octet-stream", UPLOAD_TIMEOUT)
                } catch (e: Exception) { null }
                val text = try { reply?.body?.bufferedReader(Charsets.UTF_8)?.use { it.readText().take(4096) } } catch (_: Exception) { null } ?: ""
                val json = try { JSONObject(text) } catch (_: Exception) { JSONObject() }
                when {
                    reply != null && reply.code == 200 -> {
                        attempts = 0
                        done = json.optLong("done", done + n)
                        if (json.optBoolean("complete")) {
                            report(progress(id, json.optString("name", name), total, total, "done"))
                            Log.i("RevBox", "files: sent ${total / 1024} KB to the computer")
                            return
                        }
                        report(progress(id, name, total, done, "part"))
                    }
                    reply != null && reply.code == 409 && json.has("done") -> {
                        // the computer has a different amount: start again from there
                        done = json.getLong("done")
                        input!!.close()
                        input = context.contentResolver.openInputStream(picked.uri) ?: throw IllegalStateException("unreadable")
                        skipTo(input!!, done)
                    }
                    reply == null || (reply.code >= 500 && json.optString("error").let { it.isEmpty() || it == "offline" }) -> {
                        // no answer (cable out, Wi-Fi gone): try the same piece again a few times, then give up
                        if (++attempts > 3) { report(progress(id, name, total, done, "error", context.getString(R.string.files_unreachable))); return }
                        Thread.sleep(1500L * attempts)
                        input!!.close()
                        input = context.contentResolver.openInputStream(picked.uri) ?: throw IllegalStateException("unreadable")
                        skipTo(input!!, done)
                    }
                    else -> {
                        report(progress(id, name, total, done, "error", json.optString("error").ifEmpty { context.getString(R.string.files_failed) }))
                        return
                    }
                }
            }
        } catch (e: Exception) {
            Log.w("RevBox", "files: sending failed: ${e.javaClass.simpleName}")
            report(progress(id, name, total, done, "error", context.getString(R.string.files_unreadable)))
        } finally {
            try { input?.close() } catch (_: Exception) { }
        }
    }

    /** The saved files' ids and where they are (a content URI, or a file of the app's own on Android 9 and older). */
    private fun savedMap(context: Context): JSONObject =
        try { JSONObject(context.getSharedPreferences(PREFS, Context.MODE_PRIVATE).getString(SAVED, "{}") ?: "{}") } catch (_: Exception) { JSONObject() }

    private fun remember(context: Context, id: String, where: String) = synchronized(this) {
        val map = savedMap(context)
        map.put(id, JSONObject().put("where", where).put("at", System.currentTimeMillis()))
        // keep the newest [MAX_SAVED]
        if (map.length() > MAX_SAVED) {
            val ids = map.keys().asSequence().toList().sortedBy { map.optJSONObject(it)?.optLong("at") ?: 0L }
            ids.take(map.length() - MAX_SAVED).forEach { map.remove(it) }
        }
        context.getSharedPreferences(PREFS, Context.MODE_PRIVATE).edit().putString(SAVED, map.toString()).apply()
    }

    /** The ids of the files saved on this phone, as a JSON array for the panel. */
    fun savedIds(context: Context): String = JSONArray(savedMap(context).keys().asSequence().toList()).toString()

    /** A name that is safe as a file name here (no folders, no control characters), "file" when nothing is left. */
    internal fun safeName(name: String?): String {
        val base = (name ?: "").replace('\\', '/').substringAfterLast('/')
        val clean = base.filter { !it.isISOControl() && it !in "<>:\"|?*" }.trim().trimStart('.').trimEnd('.', ' ').take(120)
        return clean.ifEmpty { "file" }
    }

    /**
     * Fetches an offered file by its id and saves it; answers the JSON the panel gets ({id, name, ok, error}). Runs on the
     * calling thread: call it from a background one.
     */
    fun save(context: Context, link: AgentLink, id: String, name: String): String {
        val fileName = safeName(name)
        fun answer(ok: Boolean, error: String? = null) =
            JSONObject().put("id", id).put("name", fileName).put("ok", ok).apply { if (error != null) put("error", error) }.toString()
        val reply = try { link.request("GET", "/api/files/get?id=${enc(id)}", DOWNLOAD_TIMEOUT) } catch (_: Exception) { null }
            ?: return answer(false, context.getString(R.string.files_unreachable))
        if (reply.code != 200) {
            try { reply.body.close() } catch (_: Exception) { }
            return answer(false, context.getString(if (reply.code == 404) R.string.files_gone else R.string.files_failed))
        }
        return try {
            val where = reply.body.use { input -> write(context, fileName, input) }
            remember(context, id, where)
            Log.i("RevBox", "files: a file from the computer was saved")
            answer(true)
        } catch (e: Exception) {
            Log.w("RevBox", "files: saving failed: ${e.javaClass.simpleName}")
            answer(false, context.getString(R.string.files_save_failed))
        }
    }

    private fun write(context: Context, name: String, input: InputStream): String {
        if (Build.VERSION.SDK_INT >= 29) {
            val values = ContentValues().apply {
                put(MediaStore.MediaColumns.DISPLAY_NAME, name)
                put(MediaStore.MediaColumns.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS + "/RevBox")
                put(MediaStore.MediaColumns.IS_PENDING, 1)
            }
            val resolver = context.contentResolver
            val uri = resolver.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, values) ?: throw IllegalStateException("no entry")
            try {
                resolver.openOutputStream(uri)?.use { out -> input.copyTo(out, 64 * 1024) } ?: throw IllegalStateException("no stream")
                resolver.update(uri, ContentValues().apply { put(MediaStore.MediaColumns.IS_PENDING, 0) }, null, null)
            } catch (e: Exception) {
                try { resolver.delete(uri, null, null) } catch (_: Exception) { }
                throw e
            }
            return uri.toString()
        }
        val dir = PhoneFilesProvider.savedDir(context)
        dir.mkdirs()
        var file = File(dir, name)
        var n = 2
        while (file.exists()) {
            val dot = name.lastIndexOf('.')
            file = File(dir, if (dot > 0) "${name.substring(0, dot)} ($n)${name.substring(dot)}" else "$name ($n)")
            n++
        }
        file.outputStream().use { out -> input.copyTo(out, 64 * 1024) }
        return PhoneFilesProvider.savedUri(file.name).toString()
    }

    /** Opens a saved file with the phone's app for its type; false when it is gone or no app opens it. */
    fun open(context: Context, id: String): Boolean {
        val where = savedMap(context).optJSONObject(id)?.optString("where")?.takeIf { it.isNotEmpty() } ?: return false
        val uri = Uri.parse(where)
        val type = try { context.contentResolver.getType(uri) } catch (_: Exception) { null } ?: "application/octet-stream"
        val view = Intent(Intent.ACTION_VIEW).setDataAndType(uri, type)
            .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION or Intent.FLAG_ACTIVITY_NEW_TASK)
        return try {
            context.startActivity(Intent.createChooser(view, null).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_GRANT_READ_URI_PERMISSION))
            true
        } catch (_: Exception) { false }
    }

    /** The intent that picks files of [kind] ("gallery": pictures and videos; anything else: any file), several at once. */
    fun pickIntent(kind: String): Intent {
        val intent = Intent(Intent.ACTION_GET_CONTENT).addCategory(Intent.CATEGORY_OPENABLE)
            .putExtra(Intent.EXTRA_ALLOW_MULTIPLE, true)
        if (kind == "gallery") {
            intent.type = "*/*"
            intent.putExtra(Intent.EXTRA_MIME_TYPES, arrayOf("image/*", "video/*"))
        } else intent.type = "*/*"
        return intent
    }

    /** The intent that takes one photo into [target], a file of [PhoneFilesProvider]'s capture folder. */
    fun cameraIntent(target: File): Intent =
        Intent(MediaStore.ACTION_IMAGE_CAPTURE)
            .putExtra(MediaStore.EXTRA_OUTPUT, PhoneFilesProvider.captureUri(target.name))
            .addFlags(Intent.FLAG_GRANT_WRITE_URI_PERMISSION or Intent.FLAG_GRANT_READ_URI_PERMISSION)

    /** Sends [uris] one after another on a thread of its own; [report] gets each progress JSON, [after] runs at the end. */
    fun sendAll(context: Context, link: AgentLink, uris: List<Uri>, report: (String) -> Unit, after: () -> Unit = {}) {
        val app = context.applicationContext
        Thread({
            try { for (uri in uris.take(50)) send(app, link, describe(app, uri), report) } finally { after() }
        }, "files-send").start()
    }

    /** The URIs a picker answered with: one (data) or several (clip data). */
    fun urisOf(data: Intent?): List<Uri> {
        if (data == null) return emptyList()
        val clip = data.clipData
        if (clip != null && clip.itemCount > 0) return (0 until clip.itemCount).mapNotNull { clip.getItemAt(it)?.uri }
        return listOfNotNull(data.data)
    }
}
