using System.Diagnostics;
using System.IO;

namespace StudioInventory.Services;

/// <summary>
/// Ab 1.40.2: In den Einstellungen sollen keine Verweise auf alte oder bisherige Ordner stehen bleiben
/// (z. B. …\Mucke\FUStudioInventar\Rechnungen nach dem Verschieben des Projektordners). Beim Start werden
/// gespeicherte Ordner auf den Standard zurückgesetzt, wenn sie
/// – dem Standardordner entsprechen,
/// – unter dem alten Namen (FUStudioInventar) liegen oder
/// – nicht mehr existieren, obwohl ihr Laufwerk erreichbar ist (ein nicht verbundenes Netzlaufwerk bleibt eingestellt).
/// Bewusst gewählte, vorhandene Ordner außerhalb des Projektordners bleiben unverändert.
/// </summary>
public static class FolderCleanup
{
    public static void Run()
    {
        foreach (var kind in FileLibrary.AllKinds)
        {
            try
            {
                if (FileLibrary.IsDefault(kind)) continue;
                var cur = FileLibrary.FolderFor(kind);
                if (IsStale(cur, FileLibrary.DefaultFolder(kind))) FileLibrary.SetFolder(kind, null);
            }
            catch (Exception ex) { Debug.WriteLine("Ablageordner prüfen: " + ex.Message); }
        }
        try
        {
            if (WebViewExporter.IsCustomFolder && IsStale(WebViewExporter.Folder, WebViewExporter.DefaultFolder))
                WebViewExporter.SetFolder(null);
        }
        catch (Exception ex) { Debug.WriteLine("WebView-Ordner prüfen: " + ex.Message); }
        try
        {
            // zuletzt verwendeter Ordner für PDF-Exporte (nur Vorschlag im Speichern-Dialog)
            var pdf = App.Db.GetMeta("pdf_folder");
            if (!string.IsNullOrWhiteSpace(pdf) && IsStale(pdf, null)) App.Db.SetMeta("pdf_folder", "");
        }
        catch (Exception ex) { Debug.WriteLine("PDF-Ordner prüfen: " + ex.Message); }
    }

    /// <summary>Ist der gespeicherte Ordner überflüssig (= Standard) oder ein Verweis auf einen alten Ort?</summary>
    public static bool IsStale(string folder, string defaultFolder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return true;
        string full;
        try { full = Path.GetFullPath(folder).TrimEnd('\\', '/'); }
        catch { return true; }
        if (defaultFolder != null &&
            string.Equals(full, Path.GetFullPath(defaultFolder).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
            return true;
        if (full.Split('\\', '/').Any(s => s.Equals(LegacyNames.OldFolder, StringComparison.OrdinalIgnoreCase) ||
                                           s.Equals(LegacyNames.OldDataFolder, StringComparison.OrdinalIgnoreCase)))
            return true;
        if (Directory.Exists(full)) return false;
        var root = Path.GetPathRoot(full);
        return !string.IsNullOrEmpty(root) && Directory.Exists(root);
    }
}
