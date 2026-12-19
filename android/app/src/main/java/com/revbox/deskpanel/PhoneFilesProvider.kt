package com.revbox.deskpanel

import android.content.ContentProvider
import android.content.ContentValues
import android.content.Context
import android.database.Cursor
import android.database.MatrixCursor
import android.net.Uri
import android.os.Environment
import android.os.ParcelFileDescriptor
import android.provider.OpenableColumns
import android.webkit.MimeTypeMap
import java.io.File
import java.io.FileNotFoundException

/**
 * The Files widget's two kinds of file that another app must reach, by a URI it is granted one at a time (not exported):
 *  - capture/photo-<time>.jpg: the camera app writes the photo the owner takes for the computer (no camera permission
 *    is needed for that, and the photo stays out of the gallery); it is removed once sent.
 *  - saved/<name>: a file from the computer saved on Android 9 and older (newer phones save into Downloads through the
 *    media store), opened by the app the owner picks.
 * Only those two folders, only plain names: a path with a folder in it, or a name that is not there, is refused.
 */
class PhoneFilesProvider : ContentProvider() {
    companion object {
        const val AUTHORITY = "com.revbox.deskpanel.files"
        private const val CAPTURE = "capture"
        private const val SAVED = "saved"

        fun captureDir(context: Context) = File(context.cacheDir, "capture")
        fun savedDir(context: Context) = File(context.getExternalFilesDir(Environment.DIRECTORY_DOWNLOADS) ?: context.filesDir, "RevBox")

        /** A new file for the next photo; [fresh] removes the photos left from before. */
        fun captureFile(context: Context, fresh: Boolean): File {
            val dir = captureDir(context)
            dir.mkdirs()
            if (fresh) dir.listFiles()?.forEach { if (System.currentTimeMillis() - it.lastModified() > 60 * 60_000L) it.delete() }
            val stamp = java.text.SimpleDateFormat("yyyyMMdd_HHmmss", java.util.Locale.US).format(java.util.Date())
            return File(dir, "IMG_$stamp.jpg")
        }

        fun captureUri(name: String): Uri = Uri.Builder().scheme("content").authority(AUTHORITY).appendPath(CAPTURE).appendPath(name).build()
        fun savedUri(name: String): Uri = Uri.Builder().scheme("content").authority(AUTHORITY).appendPath(SAVED).appendPath(name).build()

        /** The file a URI of this provider names, or null for anything else. */
        fun fileOf(context: Context, uri: Uri): File? {
            if (uri.authority != AUTHORITY) return null
            val parts = uri.pathSegments
            if (parts.size != 2) return null
            val name = parts[1]
            if (name.isEmpty() || name == "." || name == ".." || name.contains('/') || name.contains('\\')) return null
            val dir = when (parts[0]) { CAPTURE -> captureDir(context); SAVED -> savedDir(context); else -> return null }
            return File(dir, name)
        }
    }

    override fun onCreate() = true

    private fun file(uri: Uri): File = context?.let { fileOf(it, uri) } ?: throw FileNotFoundException("not a file of RevBox")

    override fun openFile(uri: Uri, mode: String): ParcelFileDescriptor {
        val f = file(uri)
        val writing = mode.contains('w')
        // only the camera's photo is written, and only into the capture folder
        if (writing && uri.pathSegments[0] != CAPTURE) throw SecurityException("read only")
        if (!writing && !f.exists()) throw FileNotFoundException(uri.toString())
        return ParcelFileDescriptor.open(f, ParcelFileDescriptor.parseMode(mode))
    }

    override fun getType(uri: Uri): String {
        val name = uri.lastPathSegment ?: return "application/octet-stream"
        val ext = name.substringAfterLast('.', "").lowercase()
        return MimeTypeMap.getSingleton().getMimeTypeFromExtension(ext) ?: "application/octet-stream"
    }

    override fun query(uri: Uri, projection: Array<out String>?, selection: String?, selectionArgs: Array<out String>?, sortOrder: String?): Cursor {
        val f = file(uri)
        val cols = projection ?: arrayOf(OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE)
        val row = cols.map { c -> when (c) { OpenableColumns.DISPLAY_NAME -> f.name; OpenableColumns.SIZE -> f.length(); else -> null } }
        return MatrixCursor(cols, 1).apply { addRow(row.toTypedArray()) }
    }

    override fun insert(uri: Uri, values: ContentValues?): Uri? = null
    override fun update(uri: Uri, values: ContentValues?, selection: String?, selectionArgs: Array<out String>?) = 0
    override fun delete(uri: Uri, selection: String?, selectionArgs: Array<out String>?) = 0
}
