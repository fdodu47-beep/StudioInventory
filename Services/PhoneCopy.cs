using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using StudioInventory.Models;
using StudioInventory.Views;

namespace StudioInventory.Services;

/// <summary>
/// Handy-Kopie (ab 1.38.0): Die Daten bleiben lokal; optional schreibt die App eine Kopie für die Android-App in
/// einen Ordner von „Google Drive für Windows“ (Konzept: SYNC.md).
/// <para>Im Ordner liegen <c>StudioInventory-Handy.zip</c> (die Handy-Ansicht wie bei der WebView, mit denselben
/// Bereichen und Angaben; ohne Lizenzschlüssel, Zugangsdaten und Dateien) und der Unterordner <c>vom-handy</c>.
/// Die Android-App legt dort je Änderung eine kleine JSON-Datei ab (zunächst neue Wünsche); die Windows-App holt sie
/// beim Start und alle 5 Minuten in den Eingang „Wünsche vom Handy“ und löscht die Datei danach.</para>
/// <para>Ordner und Ein/Aus gelten pro Rechner (Laufwerksbuchstaben von Google Drive unterscheiden sich).</para>
/// </summary>
public static class PhoneCopy
{
    public const string ZipName = "StudioInventory-Handy.zip";
    public const string InboxName = "vom-handy";

    private static string Key(string k) => k + "@" + Environment.MachineName.ToUpperInvariant();

    /// <summary>Handy-Kopie auf diesem Rechner eingeschaltet.</summary>
    public static bool Enabled
    {
        get => App.Db.GetMeta(Key("phone_on")) == "1" && Folder.Length > 0;
        set => App.Db.SetMeta(Key("phone_on"), value ? "1" : "0");
    }

    /// <summary>Zielordner (z. B. <c>G:\Meine Ablage\StudioInventory-Handy</c>), leer = nicht gewählt.</summary>
    public static string Folder
    {
        get => App.Db.GetMeta(Key("phone_dir")) ?? "";
        set => App.Db.SetMeta(Key("phone_dir"), (value ?? "").Trim());
    }

    public static string LastExport
    {
        get => App.Db.GetMeta("phone_last") ?? "";
        private set => App.Db.SetMeta("phone_last", value);
    }

    public static string ZipFile => Path.Combine(Folder, ZipName);
    public static string InboxFolder => Path.Combine(Folder, InboxName);

    /// <summary>Zwischenordner auf diesem Rechner (Vorschaubilder werden dort zwischengespeichert).</summary>
    private static string Staging => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "StudioInventory", "Handy");

    // ------------------------------------------------------------ Kopie schreiben

    /// <summary>Kopie schreiben. Gibt die Zahl der Einträge zurück.</summary>
    public static int Export()
    {
        if (Folder.Length == 0) throw new InvalidOperationException(Loc.T("Kein Ordner für die Handy-Kopie gewählt."));
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(InboxFolder);
        Directory.CreateDirectory(Staging);
        var n = WebViewExporter.ExportTo(Staging);
        // in der App kein Offline-Zwischenspeicher des Browsers – sonst würde ein alter Stand angezeigt
        foreach (var junk in new[] { "sw.js", "manifest.webmanifest" })
            try { File.Delete(Path.Combine(Staging, junk)); } catch { }
        File.WriteAllText(Path.Combine(Staging, "stand.json"), JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["format"] = 1,
            ["app"] = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "",
            ["created"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            ["computer"] = Environment.MachineName,
            ["entries"] = n,
        }));

        // erst vollständig neben dem Ziel schreiben, dann ersetzen – die Android-App sieht nie eine halbe Datei
        var tmp = ZipFile + ".tmp";
        try { File.Delete(tmp); } catch { }
        System.IO.Compression.ZipFile.CreateFromDirectory(Staging, tmp, CompressionLevel.Optimal, includeBaseDirectory: false);
        File.Move(tmp, ZipFile, true);
        // Handy-Kopie unter dem alten Namen (bis 1.39) entfernen, damit die Android-App nicht die veraltete Datei wählt
        try { var old = Path.Combine(Folder, LegacyNames.OldPhoneZip); if (File.Exists(old)) File.Delete(old); } catch { }
        LastExport = Fmt.DateAndTime(DateTime.Now);
        return n;
    }

    /// <summary>Beim Beenden aktualisieren (Fehler werden ignoriert, z. B. wenn Google Drive nicht läuft).</summary>
    public static void OnExit()
    {
        try { if (Enabled) Export(); }
        catch (Exception ex) { OnlineLog.Write("Handy-Kopie: " + ex.Message); }
    }

    // ------------------------------------------------------------ Änderungen vom Handy

    /// <summary>
    /// Dateien aus „vom-handy“ in den Eingang übernehmen. Format (eine Datei je Änderung):
    /// <c>{"type":"wish","name":"Moog Labyrinth","price":650,"url":"https://…","note":"…","created":"2026-12-03T10:15:00"}</c>.
    /// Unbekannte Arten bleiben liegen (für spätere Versionen). Gibt die Zahl der neuen Einträge zurück.
    /// </summary>
    public static int ImportInbox()
    {
        if (!Enabled || !Directory.Exists(InboxFolder)) return 0;
        int n = 0;
        foreach (var file in Directory.GetFiles(InboxFolder, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                var r = doc.RootElement;
                var type = Str(r, "type");
                if (type != "wish") continue;
                var created = Str(r, "created");
                var item = new WishInboxItem
                {
                    Source = "android",
                    Received = DateTime.TryParse(created, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var when)
                        ? when.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                        : DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    Name = Str(r, "name"),
                    Url = Str(r, "url"),
                    Text = Str(r, "note"),
                    Price = r.TryGetProperty("price", out var p) && p.ValueKind == JsonValueKind.Number ? p.GetDouble() : null,
                };
                if (item.Name.Length == 0 && item.Url.Length == 0) { File.Delete(file); continue; }
                App.Db.AddWishInbox(item);
                File.Delete(file);
                n++;
            }
            catch (IOException) { /* Datei wird gerade von Google Drive geschrieben – beim nächsten Mal */ }
            catch (Exception ex) { OnlineLog.Write($"Handy-Kopie: {Path.GetFileName(file)}: {ex.Message}"); }
        }
        if (n > 0) TelegramInbox.Notify();
        return n;
    }

    private static string Str(JsonElement r, string name) =>
        r.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "").Trim() : "";

    /// <summary>Beim Start und alle 5 Minuten nach Änderungen vom Handy sehen.</summary>
    public static async void StartPolling()
    {
        await Task.Delay(TimeSpan.FromSeconds(20));
        while (true)
        {
            try
            {
                var n = await Task.Run(ImportInbox);
                if (n > 0)
                    Toast.Show(Loc.N(n, "{0} neuer Wunsch aus der Android-App – siehe Wishlist.", "{0} neue Wünsche aus der Android-App – siehe Wishlist."),
                        "Android", Toast.Kind.Info, translate: false);
            }
            catch (Exception ex) { OnlineLog.Write("Handy-Kopie: " + ex.Message); }
            await Task.Delay(TimeSpan.FromMinutes(5));
        }
    }
}
