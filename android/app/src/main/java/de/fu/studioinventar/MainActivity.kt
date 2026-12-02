package de.fu.studioinventar

import android.app.Activity
import android.app.AlertDialog
import android.content.Intent
import android.net.Uri
import android.os.Bundle
import android.text.InputType
import android.view.Menu
import android.view.MenuItem
import android.webkit.JavascriptInterface
import android.webkit.WebResourceRequest
import android.webkit.WebResourceResponse
import android.webkit.WebView
import android.webkit.WebViewClient
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.Toast
import androidx.webkit.WebViewAssetLoader
import org.json.JSONObject
import java.io.File
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale
import java.util.zip.ZipInputStream

/**
 * FU Studio Inventar für Android (erste Version, ab 1.38.0).
 *
 * - Liest die Handy-Kopie „FUStudioInventar-Handy.zip“, die die Windows-App in Google Drive ablegt
 *   (Auswahl über die Android-Dateiauswahl, der Zugriff wird gemerkt), entpackt sie ins App-Verzeichnis
 *   und zeigt sie offline an – dieselbe Ansicht wie die WebView.
 * - „Neuer Wunsch“ speichert eine kleine JSON-Datei; als Ort den Ordner „vom-handy“ neben der Kopie wählen.
 *   Die Windows-App holt sie in den Eingang „Wünsche vom Handy“.
 */
class MainActivity : Activity() {

    private lateinit var web: WebView
    private val prefs by lazy { getSharedPreferences("fusi", MODE_PRIVATE) }
    private val copyDir by lazy { File(filesDir, "copy") }
    private var pendingWish: String? = null
    private var lastError: String = ""

    companion object {
        private const val PICK_ZIP = 1
        private const val SAVE_WISH = 2
        private const val HOST = "https://appassets.androidplatform.net"
        private const val MENU_REFRESH = 1
        private const val MENU_WISH = 2
        private const val MENU_PICK = 3
        private const val MENU_INFO = 4
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        web = WebView(this)
        setContentView(web)
        web.settings.javaScriptEnabled = true
        web.settings.domStorageEnabled = true

        val loader = WebViewAssetLoader.Builder()
            .addPathHandler("/copy/", WebViewAssetLoader.InternalStoragePathHandler(this, copyDir))
            .addPathHandler("/assets/", WebViewAssetLoader.AssetsPathHandler(this))
            .build()

        web.webViewClient = object : WebViewClient() {
            override fun shouldInterceptRequest(view: WebView, request: WebResourceRequest): WebResourceResponse? =
                loader.shouldInterceptRequest(request.url)

            override fun shouldOverrideUrlLoading(view: WebView, request: WebResourceRequest): Boolean {
                val url = request.url
                if (url.host == "appassets.androidplatform.net") return false
                // Links zu Herstellern, Shops usw. im Browser öffnen
                try { startActivity(Intent(Intent.ACTION_VIEW, url)) } catch (_: Exception) { }
                return true
            }
        }
        web.addJavascriptInterface(Bridge(), "FUApp")

        if (savedInstanceState != null) web.restoreState(savedInstanceState) else showContent()
        // beim Start den neuesten Stand holen, falls eine Kopie gewählt ist
        if (savedInstanceState == null && prefs.getString("zip", null) != null) refresh(quiet = true)
    }

    override fun onSaveInstanceState(outState: Bundle) {
        super.onSaveInstanceState(outState)
        web.saveState(outState)
    }

    private fun hasCopy() = File(copyDir, "index.html").exists()

    private fun showContent() {
        web.loadUrl(if (hasCopy()) "$HOST/copy/index.html" else "$HOST/assets/start.html")
    }

    inner class Bridge {
        @JavascriptInterface
        fun pick() = runOnUiThread { pickZip() }

        @JavascriptInterface
        fun lastError(): String = lastError
    }

    // ------------------------------------------------------------ Kopie wählen und einlesen

    private fun pickZip() {
        val i = Intent(Intent.ACTION_OPEN_DOCUMENT).apply {
            addCategory(Intent.CATEGORY_OPENABLE)
            type = "*/*"
            putExtra(Intent.EXTRA_MIME_TYPES, arrayOf("application/zip", "application/x-zip-compressed", "application/octet-stream"))
        }
        startActivityForResult(i, PICK_ZIP)
    }

    private fun refresh(quiet: Boolean = false) {
        val s = prefs.getString("zip", null)
        if (s == null) { pickZip(); return }
        importZip(Uri.parse(s), quiet)
    }

    private fun importZip(uri: Uri, quiet: Boolean) {
        Thread {
            try {
                val tmp = File(filesDir, "copy.new")
                tmp.deleteRecursively()
                tmp.mkdirs()
                val root = tmp.canonicalPath + File.separator
                val input = contentResolver.openInputStream(uri) ?: throw IllegalStateException("Datei nicht lesbar")
                ZipInputStream(input.buffered()).use { zip ->
                    while (true) {
                        val e = zip.nextEntry ?: break
                        val out = File(tmp, e.name.replace('\\', '/'))
                        if (!out.canonicalPath.startsWith(root)) continue   // Schutz vor „../“ im Archiv
                        if (e.isDirectory) { out.mkdirs(); continue }
                        out.parentFile?.mkdirs()
                        out.outputStream().use { zip.copyTo(it) }
                    }
                }
                if (!File(tmp, "index.html").exists()) throw IllegalStateException("Das ist keine Handy-Kopie von FU Studio Inventar.")
                copyDir.deleteRecursively()
                if (!tmp.renameTo(copyDir)) throw IllegalStateException("Kopie konnte nicht gespeichert werden.")
                lastError = ""
                runOnUiThread {
                    web.clearCache(true)
                    showContent()
                    if (!quiet) Toast.makeText(this, "Stand aktualisiert", Toast.LENGTH_SHORT).show()
                }
            } catch (ex: Exception) {
                lastError = "Die Handy-Kopie konnte nicht gelesen werden: ${ex.message ?: ex.javaClass.simpleName}"
                runOnUiThread {
                    if (hasCopy()) Toast.makeText(this, lastError + " – es bleibt der letzte Stand.", Toast.LENGTH_LONG).show()
                    else showContent()
                }
            }
        }.start()
    }

    // ------------------------------------------------------------ Neuer Wunsch

    private fun newWish() {
        val pad = (16 * resources.displayMetrics.density).toInt()
        val box = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL; setPadding(pad, pad / 2, pad, 0) }
        fun field(hint: String, type: Int) = EditText(this).apply { this.hint = hint; inputType = type; box.addView(this) }
        val name = field("Gerät, z. B. Moog Labyrinth", InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_SENTENCES)
        val price = field("Zielpreis in € (optional)", InputType.TYPE_CLASS_NUMBER or InputType.TYPE_NUMBER_FLAG_DECIMAL)
        val url = field("Link zum Shop (optional)", InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_VARIATION_URI)
        val note = field("Notiz (optional)", InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_MULTI_LINE)

        AlertDialog.Builder(this)
            .setTitle("Neuer Wunsch")
            .setMessage("Wird als Datei gespeichert – wähle im nächsten Schritt den Ordner „vom-handy“ neben der Handy-Kopie.")
            .setView(box)
            .setNegativeButton("Abbrechen", null)
            .setPositiveButton("Weiter") { _, _ ->
                val n = name.text.toString().trim()
                val u = url.text.toString().trim()
                if (n.isEmpty() && u.isEmpty()) {
                    Toast.makeText(this, "Bitte einen Namen oder Link eingeben.", Toast.LENGTH_SHORT).show()
                    return@setPositiveButton
                }
                val now = Date()
                val json = JSONObject()
                    .put("type", "wish")
                    .put("name", n)
                    .put("url", u)
                    .put("note", note.text.toString().trim())
                    .put("created", SimpleDateFormat("yyyy-MM-dd'T'HH:mm:ss", Locale.ROOT).format(now))
                price.text.toString().replace(',', '.').trim().toDoubleOrNull()?.let { json.put("price", it) }
                pendingWish = json.toString()
                val i = Intent(Intent.ACTION_CREATE_DOCUMENT).apply {
                    addCategory(Intent.CATEGORY_OPENABLE)
                    type = "application/json"
                    putExtra(Intent.EXTRA_TITLE, "wunsch-" + SimpleDateFormat("yyyyMMdd-HHmmss", Locale.ROOT).format(now) + ".json")
                }
                startActivityForResult(i, SAVE_WISH)
            }
            .show()
    }

    private fun writeWish(uri: Uri) {
        val text = pendingWish ?: return
        pendingWish = null
        try {
            contentResolver.openOutputStream(uri, "w")?.use { it.write(text.toByteArray(Charsets.UTF_8)) }
            Toast.makeText(this, "Wunsch gespeichert – die Windows-App übernimmt ihn beim nächsten Abgleich.", Toast.LENGTH_LONG).show()
        } catch (ex: Exception) {
            Toast.makeText(this, "Speichern fehlgeschlagen: ${ex.message}", Toast.LENGTH_LONG).show()
        }
    }

    @Deprecated("Activity-Ergebnis (einfach, ohne AndroidX)")
    override fun onActivityResult(requestCode: Int, resultCode: Int, data: Intent?) {
        super.onActivityResult(requestCode, resultCode, data)
        val uri = data?.data
        if (resultCode != RESULT_OK || uri == null) { pendingWish = null; return }
        when (requestCode) {
            PICK_ZIP -> {
                try { contentResolver.takePersistableUriPermission(uri, Intent.FLAG_GRANT_READ_URI_PERMISSION) } catch (_: Exception) { }
                prefs.edit().putString("zip", uri.toString()).apply()
                importZip(uri, quiet = false)
            }
            SAVE_WISH -> writeWish(uri)
        }
    }

    // ------------------------------------------------------------ Menü und Zurück

    override fun onCreateOptionsMenu(menu: Menu): Boolean {
        menu.add(0, MENU_REFRESH, 0, "Aktualisieren").setShowAsAction(MenuItem.SHOW_AS_ACTION_IF_ROOM)
        menu.add(0, MENU_WISH, 1, "Neuer Wunsch …").setShowAsAction(MenuItem.SHOW_AS_ACTION_IF_ROOM)
        menu.add(0, MENU_PICK, 2, "Andere Handy-Kopie wählen …")
        menu.add(0, MENU_INFO, 3, "Info")
        return true
    }

    override fun onOptionsItemSelected(item: MenuItem): Boolean {
        when (item.itemId) {
            MENU_REFRESH -> refresh()
            MENU_WISH -> newWish()
            MENU_PICK -> pickZip()
            MENU_INFO -> AlertDialog.Builder(this)
                .setTitle("FU Studio Inventar")
                .setMessage("Version " + packageManager.getPackageInfo(packageName, 0).versionName +
                        "\n\nZeigt die Handy-Kopie aus Google Drive. Deine Hauptdaten bleiben in der Windows-App.")
                .setPositiveButton("OK", null).show()
            else -> return super.onOptionsItemSelected(item)
        }
        return true
    }

    @Deprecated("Zurück-Taste: erst in der Ansicht zurück")
    override fun onBackPressed() {
        if (web.canGoBack()) web.goBack() else super.onBackPressed()
    }
}
