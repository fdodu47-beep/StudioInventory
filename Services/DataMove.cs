using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;

namespace StudioInventory.Services;

/// <summary>
/// Ab 1.40.3: Datenordner samt Inhalt an einen beliebigen Ort verschieben (Einstellungen → „Datenordner verschieben …“).
/// Verschoben werden der Datenordner (Datenbank, Bilder, Dokumente, Backups) und die Ordner der App im Projektordner
/// daneben: Rechnungen, Manuals, Software, Presets, Samples, Firmware, Treiber, Localization und Skins.
/// Der Umzug läuft beim nächsten Programmstart, bevor die Datenbank geöffnet wird – so ist keine Datei in Benutzung.
/// Vorhandene Dateien am Ziel werden nie überschrieben; was dort schon liegt, bleibt am alten Ort stehen.
/// </summary>
public static class DataMove
{
    private static string PendingFile => Path.Combine(DataLocation.SettingsDir, "umzug.txt");

    /// <summary>Ordner der App im Projektordner, die zusammen mit dem Datenordner umziehen.</summary>
    public static IEnumerable<string> CompanionFolders =>
        FileLibrary.AllKinds.Concat(new[] { "Localization", "Skins" });

    /// <summary>Neuer Datenordner, wenn der Projektordner nach <paramref name="targetProject"/> verschoben wird.</summary>
    public static string NewDataDir(string currentDataDir, string targetProject) =>
        Path.Combine(targetProject, Path.GetFileName(Path.GetFullPath(currentDataDir).TrimEnd('\\', '/')));

    /// <summary>Umzug für den nächsten Start vormerken.</summary>
    public static void Schedule(string currentDataDir, string targetProject)
    {
        Directory.CreateDirectory(DataLocation.SettingsDir);
        File.WriteAllText(PendingFile,
            "# StudioInventory – vorgemerkter Umzug des Datenordners (wird beim nächsten Start ausgeführt)\r\n" +
            "data=" + Path.GetFullPath(currentDataDir).TrimEnd('\\') + "\r\n" +
            "target=" + Path.GetFullPath(targetProject).TrimEnd('\\') + "\r\n" +
            "pid=" + Environment.ProcessId + "\r\n", Encoding.UTF8);
    }

    public static bool HasPending => File.Exists(PendingFile);

    /// <summary>Beim Start (vor dem Öffnen der Datenbank): vorgemerkten Umzug ausführen, mit Fortschrittsfenster.</summary>
    public static void RunPending()
    {
        if (!HasPending) return;
        string data = null, target = null;
        int pid = 0;
        try
        {
            foreach (var line in File.ReadAllLines(PendingFile, Encoding.UTF8))
            {
                if (line.StartsWith("data=")) data = line[5..].Trim();
                else if (line.StartsWith("target=")) target = line[7..].Trim();
                else if (line.StartsWith("pid=")) int.TryParse(line[4..].Trim(), out pid);
            }
        }
        catch { }
        try { File.Delete(PendingFile); } catch { }
        if (string.IsNullOrEmpty(data) || string.IsNullOrEmpty(target) || !Directory.Exists(data)) return;

        // das bisherige Fenster (Neustart) muss erst ganz beendet sein
        if (pid > 0 && pid != Environment.ProcessId)
            try { Process.GetProcessById(pid).WaitForExit(30000); } catch { /* läuft schon nicht mehr */ }

        // Fortschrittsfenster: der Umzug läuft im Hintergrund, die Oberfläche bleibt bedienbar
        var app = Application.Current;
        var oldMode = app.ShutdownMode;
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var text = new TextBlock { Text = Loc.T("Datenordner wird verschoben …"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(20) };
        var win = new Window
        {
            Title = "StudioInventory",
            Width = 520, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ResizeMode = ResizeMode.NoResize,
            Content = text,
        };
        Result result = null;
        Exception error = null;
        var progress = new Progress<string>(s => text.Text = Loc.T("Datenordner wird verschoben …") + "\n\n" + s);
        win.Show();
        var task = Task.Run(() =>
        {
            try { result = Move(data, target, progress); }
            catch (Exception ex) { error = ex; }
        });
        var frame = new DispatcherFrame();
        task.ContinueWith(_ => win.Dispatcher.InvokeAsync(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
        win.Close();
        app.ShutdownMode = oldMode;

        if (error != null || result == null)
        {
            Dlg.Show(Loc.F("Der Datenordner konnte nicht verschoben werden:\n\n{0}\n\nDer bisherige Datenordner wird weiter verwendet.", error?.Message ?? ""),
                "StudioInventory", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        DataLocation.Set(result.NewDataDir);
        var msg = Loc.F("Der Datenordner wurde verschoben nach:\n{0}", result.NewDataDir);
        if (result.Skipped.Count > 0)
            msg += "\n\n" + Loc.F("{0} Dateien lagen am Ziel schon und wurden nicht überschrieben. Sie sind im bisherigen Ordner geblieben:\n{1}",
                result.Skipped.Count, result.OldProject);
        Dlg.Show(msg, "StudioInventory", MessageBoxButton.OK, result.Skipped.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }

    public sealed class Result
    {
        public string NewDataDir { get; init; } = "";
        public string OldProject { get; init; } = "";
        public List<string> Skipped { get; } = new();
    }

    /// <summary>
    /// Datenordner und die App-Ordner daneben verschieben. Die Datenbank wird zuerst kopiert und geprüft;
    /// erst danach werden die Quelldateien entfernt.
    /// </summary>
    public static Result Move(string dataDir, string targetProject, IProgress<string> progress = null)
    {
        dataDir = Path.GetFullPath(dataDir).TrimEnd('\\', '/');
        targetProject = Path.GetFullPath(targetProject).TrimEnd('\\', '/');
        var oldProject = Path.GetDirectoryName(dataDir);
        var newData = NewDataDir(dataDir, targetProject);
        if (File.Exists(Path.Combine(newData, Data.Database.DbFileName)))
            throw new IOException(Loc.F("Im Ziel liegt bereits eine Inventar-Datenbank:\n{0}", newData));
        if (IsInside(targetProject, dataDir) || string.Equals(targetProject, oldProject, StringComparison.OrdinalIgnoreCase))
            throw new IOException(Loc.T("Das Ziel darf nicht der bisherige Ordner sein und nicht darin liegen."));
        if (!string.IsNullOrEmpty(oldProject) && CompanionFolders.Any(n => IsInside(targetProject, Path.Combine(oldProject, n))))
            throw new IOException(Loc.T("Das Ziel darf nicht der bisherige Ordner sein und nicht darin liegen."));

        // 1. Datenbank kopieren und prüfen – sie ist das Wichtigste
        var srcDb = Path.Combine(dataDir, Data.Database.DbFileName);
        Directory.CreateDirectory(newData);
        if (File.Exists(srcDb))
        {
            progress?.Report(Data.Database.DbFileName);
            int before = Data.Database.CountDevicesIn(srcDb);
            var dstDb = Path.Combine(newData, Data.Database.DbFileName);
            File.Copy(srcDb, dstDb, false);
            SqliteConnection.ClearAllPools();
            int after = Data.Database.CountDevicesIn(dstDb);
            if (after != before)
            {
                try { File.Delete(dstDb); } catch { }
                throw new IOException(Loc.T("Die Kopie der Datenbank ist nicht vollständig. Es wurde nichts verschoben."));
            }
        }

        var result = new Result { NewDataDir = newData, OldProject = oldProject ?? dataDir };
        // 2. übrige Dateien des Datenordners
        MoveTree(dataDir, newData, result, progress, skipNames: new[] { InstanceLock.FileName });
        // 3. App-Ordner neben dem Datenordner (nur wenn es einen Projektordner gibt)
        if (!string.IsNullOrEmpty(oldProject) && !IsRoot(oldProject))
            foreach (var name in CompanionFolders)
            {
                var src = Path.Combine(oldProject, name);
                if (Directory.Exists(src)) MoveTree(src, Path.Combine(targetProject, name), result, progress);
            }
        // 4. Datenbank am alten Ort erst jetzt entfernen
        if (File.Exists(srcDb)) TryDelete(srcDb);
        DeleteEmptyDirs(dataDir);
        if (!string.IsNullOrEmpty(oldProject) && !IsRoot(oldProject) && Directory.Exists(oldProject) &&
            !Directory.EnumerateFileSystemEntries(oldProject).Any())
            try { Directory.Delete(oldProject); } catch { }
        return result;
    }

    private static void MoveTree(string src, string dst, Result result, IProgress<string> progress, string[] skipNames = null)
    {
        // gleiches Laufwerk und Ziel noch nicht vorhanden: ganzen Ordner in einem Schritt umbenennen
        if (!Directory.Exists(dst) && SameVolume(src, dst) && skipNames == null)
        {
            progress?.Report(Path.GetFileName(src));
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            try { Directory.Move(src, dst); return; }
            catch (IOException) { /* z. B. Datei gesperrt – dann einzeln */ }
        }
        Directory.CreateDirectory(dst);
        foreach (var file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(src, file);
            var name = Path.GetFileName(file);
            if (skipNames != null && skipNames.Contains(name, StringComparer.OrdinalIgnoreCase)) { TryDelete(file); continue; }
            if (string.Equals(name, Data.Database.DbFileName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(Path.GetDirectoryName(rel), "", StringComparison.Ordinal)) continue;   // schon kopiert
            var target = Path.Combine(dst, rel);
            if (File.Exists(target)) { result.Skipped.Add(file); continue; }
            progress?.Report(Path.Combine(Path.GetFileName(src), rel));
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            try { File.Move(file, target); }
            catch (Exception ex) { Debug.WriteLine("Verschieben: " + ex.Message); result.Skipped.Add(file); }
        }
        DeleteEmptyDirs(src);
    }

    private static void DeleteEmptyDirs(string dir)
    {
        try
        {
            if (!Directory.Exists(dir)) return;
            foreach (var sub in Directory.GetDirectories(dir)) DeleteEmptyDirs(sub);
            if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
        catch { }
    }

    private static void TryDelete(string file) { try { File.Delete(file); } catch { } }

    private static bool SameVolume(string a, string b) =>
        string.Equals(Path.GetPathRoot(Path.GetFullPath(a)), Path.GetPathRoot(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);

    private static bool IsRoot(string dir) =>
        string.Equals(Path.GetPathRoot(dir)?.TrimEnd('\\', '/'), dir.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

    public static bool IsInside(string path, string folder) =>
        (Path.GetFullPath(path).TrimEnd('\\', '/') + "\\").StartsWith(Path.GetFullPath(folder).TrimEnd('\\', '/') + "\\", StringComparison.OrdinalIgnoreCase);
}
