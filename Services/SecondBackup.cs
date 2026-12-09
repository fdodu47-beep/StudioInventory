using System.Globalization;
using System.Windows;

namespace StudioInventory.Services;

/// <summary>
/// Zweites Sicherungsziel (ab 1.28.0), z. B. eine externe Platte: eine Kopie, die ein Synchronisationsfehler nicht
/// erreicht. Das Ziel wird pro Rechner eingestellt (Laufwerksbuchstaben unterscheiden sich).
/// <para>Aufbau im Ziel: <c>StudioInventory-Sicherung\Data\inventar.db</c> (aktueller Stand) mit
/// <c>Data\Backups</c> (datierte Stände), <c>Data\images</c>/<c>files</c> und die Ablageordner (Manuals, Rechnungen …)
/// mit derselben Struktur wie im Projektordner – die Kopie lässt sich direkt als Datenordner öffnen.</para>
/// <para>Dateien werden nur hinzugefügt oder aktualisiert, nie gelöscht: Verschwindet im Projektordner etwas,
/// bleibt die Kopie erhalten. Eine geänderte Datei ersetzt die alte erst, nachdem diese nach <c>_Ersetzt\Datum</c>
/// verschoben wurde.</para>
/// </summary>
public static class SecondBackup
{
    public const string RootName = "StudioInventory-Sicherung";
    private const string ReplacedName = "_Ersetzt";
    private const int KeepDb = 30;

    private static string Key(string k) => k + "@" + Environment.MachineName.ToUpperInvariant();

    /// <summary>Zielordner auf diesem Rechner (leer = aus).</summary>
    public static string Target
    {
        get => App.Db.GetMeta(Key("backup2_dir")) ?? "";
        set => App.Db.SetMeta(Key("backup2_dir"), (value ?? "").Trim());
    }

    public static bool Configured => !string.IsNullOrWhiteSpace(Target);

    /// <summary>Ablageordner und Bilder mitsichern (sonst nur die Datenbank).</summary>
    public static bool IncludeFiles
    {
        get => App.Db.GetMeta(Key("backup2_files")) != "0";
        set => App.Db.SetMeta(Key("backup2_files"), value ? "1" : "0");
    }

    public static DateTime? LastSuccess
    {
        get => DateTime.TryParse(App.Db.GetMeta(Key("backup2_last")), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d) ? d : null;
        private set => App.Db.SetMeta(Key("backup2_last"), value?.ToString("o", CultureInfo.InvariantCulture) ?? "");
    }

    /// <summary>Ergebnis des letzten Laufs (deutscher Text mit Platzhaltern, Anzeige über Loc).</summary>
    public static string LastResult
    {
        get => App.Db.GetMeta(Key("backup2_result")) ?? "";
        private set => App.Db.SetMeta(Key("backup2_result"), value ?? "");
    }

    public static bool LastFailed => App.Db.GetMeta(Key("backup2_failed")) == "1";
    private static void SetFailed(bool f) => App.Db.SetMeta(Key("backup2_failed"), f ? "1" : "0");

    /// <summary>Hinweis in der Übersicht: Ziel eingestellt, aber seit 14 Tagen keine erfolgreiche Sicherung.</summary>
    public static bool Overdue => Configured && (LastSuccess is not DateTime d || (DateTime.Now - d).TotalDays > 14);

    public static string RootFolder
    {
        get
        {
            var root = Path.Combine(Target, RootName);
            // Sicherung unter dem alten Ordnernamen (bis 1.39) weiterführen statt neu anzulegen
            try
            {
                var old = Path.Combine(Target, LegacyNames.OldBackupRoot);
                if (!Directory.Exists(root) && Directory.Exists(old)) Directory.Move(old, root);
            }
            catch { }
            return root;
        }
    }

    public static bool Running { get; private set; }
    public static event Action StateChanged;

    private static CancellationTokenSource _cts;

    /// <summary>Im Hintergrund starten (beim Programmstart mit Verzögerung bzw. über „Jetzt sichern“).</summary>
    /// <summary>Letztes Ergebnis in der gewählten Sprache.</summary>
    public static string LastResultText =>
        string.Join("  ·  ", (LastResult ?? "").Split("  ·  ", StringSplitOptions.RemoveEmptyEntries).Select(Loc.T));

    public static Task RunInBackground(TimeSpan delay = default, bool notify = false)
    {
        if (!Configured || Running) return Task.CompletedTask;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        return Task.Run(async () =>
        {
            try { if (delay > TimeSpan.Zero) await Task.Delay(delay, token); } catch { return; }
            var ok = Run(IncludeFiles, token);
            if (notify)
                Views.Toast.Show(LastResultText, Loc.T(ok ? "Zweite Sicherung fertig" : "Zweite Sicherung fehlgeschlagen"),
                    ok ? Views.Toast.Kind.Success : Views.Toast.Kind.Warning, translate: false);
        });
    }

    public static void Cancel() { try { _cts?.Cancel(); } catch { } }

    /// <summary>Beim Beenden: laufende Dateikopie abbrechen und nur die Datenbank sichern (schnell).</summary>
    public static void OnExit()
    {
        if (!Configured) return;
        Cancel();
        for (int i = 0; i < 50 && Running; i++) Thread.Sleep(100);
        if (Running) return;
        try
        {
            // nur, wenn sich die Datenbank seit der letzten Sicherung geändert hat
            if (LastSuccess is DateTime last && File.GetLastWriteTime(App.Db.DbPath) <= last && !LastFailed) return;
            Run(false, CancellationToken.None);
        }
        catch { }
    }

    /// <summary>Sicherung ausführen. Liefert false, wenn das Ziel nicht erreichbar war oder ein Fehler auftrat.</summary>
    public static bool Run(bool withFiles, CancellationToken token)
    {
        if (!Configured || Running) return false;
        Running = true;
        Notify();
        int copied = 0, updated = 0, errors = 0;
        try
        {
            var target = Target;
            var drive = Path.GetPathRoot(Path.GetFullPath(target));
            if (string.IsNullOrEmpty(drive) || !Directory.Exists(drive) || !Directory.Exists(target))
            {
                LastResult = "Ziel nicht erreichbar – ist das Laufwerk angeschlossen?";
                SetFailed(true);
                return false;
            }
            var root = RootFolder;
            var data = Path.Combine(root, "Data");
            Directory.CreateDirectory(Path.Combine(data, "Backups"));

            // Datenbank: konsistente Kopie, als aktueller Stand und datiert
            var stamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
            var tmp = Path.Combine(data, "inventar.db.part");
            App.Db.BackupTo(tmp);
            var dated = Path.Combine(data, "Backups", $"inventar_{stamp}.db");
            File.Copy(tmp, dated, true);
            File.Move(tmp, Path.Combine(data, "inventar.db"), true);
            foreach (var old in new DirectoryInfo(Path.Combine(data, "Backups")).GetFiles("inventar_*.db")
                         .OrderByDescending(f => f.Name).Skip(KeepDb))
                try { old.Delete(); } catch { }

            if (withFiles)
            {
                var replaced = Path.Combine(root, ReplacedName, DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                var projectRoot = FileLibrary.ProjectRoot;
                var sources = new List<(string Src, string Dest)>
                {
                    (Path.Combine(App.Db.DataDir, "images"), Path.Combine(data, "images")),
                    (Path.Combine(App.Db.DataDir, "files"), Path.Combine(data, "files")),
                    (Path.Combine(projectRoot, "Localization"), Path.Combine(root, "Localization")),
                };
                foreach (var kind in FileLibrary.AllKinds)
                {
                    var src = kind == FileLibrary.KindInvoices ? FileLibrary.Invoices : FileLibrary.ConfiguredFolder(kind);
                    if (string.IsNullOrWhiteSpace(src)) continue;
                    string rel;
                    try { rel = Path.GetRelativePath(projectRoot, src); } catch { rel = kind; }
                    // Ordner außerhalb des Projektordners: unter _Weitere\<Art>
                    if (rel.StartsWith("..") || Path.IsPathRooted(rel)) rel = Path.Combine("_Weitere", kind);
                    sources.Add((src, Path.Combine(root, rel)));
                }
                foreach (var (src, dest) in sources)
                {
                    if (!Directory.Exists(src)) continue;
                    foreach (var file in SafeFiles(src))
                    {
                        if (token.IsCancellationRequested) break;
                        var rel = Path.GetRelativePath(src, file);
                        var to = Path.Combine(dest, rel);
                        try
                        {
                            var fi = new FileInfo(file);
                            var ti = new FileInfo(to);
                            if (ti.Exists && ti.Length == fi.Length && Math.Abs((ti.LastWriteTimeUtc - fi.LastWriteTimeUtc).TotalSeconds) < 3) continue;
                            Directory.CreateDirectory(Path.GetDirectoryName(to));
                            var part = to + ".part";
                            File.Copy(file, part, true);
                            File.SetLastWriteTimeUtc(part, fi.LastWriteTimeUtc);
                            if (ti.Exists)
                            {
                                // alte Fassung aufheben, dann ersetzen
                                var keep = Path.Combine(replaced, Path.GetRelativePath(root, to));
                                Directory.CreateDirectory(Path.GetDirectoryName(keep));
                                File.Move(to, keep, true);
                                updated++;
                            }
                            else copied++;
                            File.Move(part, to, true);
                        }
                        catch { errors++; }
                    }
                    if (token.IsCancellationRequested) break;
                }
            }

            LastSuccess = DateTime.Now;
            SetFailed(false);
            var parts = new List<string> { "Datenbank gesichert" };
            if (withFiles)
            {
                parts.Add(token.IsCancellationRequested ? "Dateien abgebrochen (wird beim nächsten Start fortgesetzt)"
                         : $"{copied} neue und {updated} geänderte Dateien");
                if (errors > 0) parts.Add($"{errors} Dateien nicht kopiert");
            }
            LastResult = string.Join("  ·  ", parts);
            return true;
        }
        catch (Exception ex)
        {
            LastResult = "Fehler: " + ex.Message;
            SetFailed(true);
            return false;
        }
        finally
        {
            Running = false;
            Notify();
        }
    }

    private static IEnumerable<string> SafeFiles(string dir)
    {
        var stack = new Stack<string>();
        stack.Push(dir);
        while (stack.Count > 0)
        {
            var d = stack.Pop();
            string[] files = Array.Empty<string>(), dirs = Array.Empty<string>();
            try { files = Directory.GetFiles(d); dirs = Directory.GetDirectories(d); } catch { }
            foreach (var f in files)
            {
                var n = Path.GetFileName(f);
                if (n.EndsWith(".part", StringComparison.OrdinalIgnoreCase) || n.StartsWith("~$") || n.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase)
                    || n.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                yield return f;
            }
            foreach (var s in dirs)
            {
                var n = Path.GetFileName(s);
                if (n.StartsWith(".") || n.Equals("@eaDir", StringComparison.OrdinalIgnoreCase) || n.Equals("#recycle", StringComparison.OrdinalIgnoreCase)) continue;
                stack.Push(s);
            }
        }
    }

    private static void Notify()
    {
        try { Application.Current?.Dispatcher.BeginInvoke(new Action(() => StateChanged?.Invoke())); } catch { }
    }
}
