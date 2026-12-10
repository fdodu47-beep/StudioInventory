using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using StudioInventory.Data;
using StudioInventory.Models;
using StudioInventory.Services;
using Microsoft.Data.Sqlite;

namespace StudioInventory;

public partial class App : Application
{
    public static Database Db { get; private set; }

    /// <summary>Nach einer Wiederherstellung nicht sofort wieder sichern.</summary>
    public static bool SkipAutoBackup { get; set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        // Ab 1.40.0: Einstellungen und Daten unter dem neuen Namen weiterführen (einmalig)
        LegacyNames.Migrate();
        // ab 1.40.2: Aufruf aus dem Setup – Demo-Daten im Anwendungsordner anlegen, sofern dort noch keine Daten liegen
        if (e.Args.Any(x => string.Equals(x, DemoArg, StringComparison.OrdinalIgnoreCase)))
        {
            CreateDemoData();
            StartupUri = null;
            Shutdown(0);
            return;
        }
        // Sprache und Region (Datum/Zahlen) dieses Rechners laden – setzt auch die Kultur des Programms
        Loc.Init();
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(Fmt.Region)));

        DispatcherUnhandledException += OnUnhandled;
        // Kein Fenster höher als der freie Bildschirm (sonst verschwindet die Fußleiste mit „Speichern“ hinter der Taskleiste)
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler(FitToWorkArea));
        // einheitlich in allen Dialogen (ab 1.28.0): Esc bzw. Strg+W schließt (nach offenen Auswahllisten, die Esc selbst verarbeiten)
        EventManager.RegisterClassHandler(typeof(Window), UIElement.KeyDownEvent, new System.Windows.Input.KeyEventHandler(DialogKeys));
        Services.SkinManager.ApplySaved();

        // ab 1.40.3: vorgemerkten Umzug des Datenordners ausführen, bevor die Datenbank geöffnet wird
        try { DataMove.RunPending(); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Umzug: " + ex.Message); }

        var dataDir = ResolveDataDir();
        if (dataDir == null || !CheckLock(dataDir)) { StartupUri = null; Shutdown(0); return; }

        try
        {
            Db = new Database(dataDir, _seedDemo);
        }
        catch (Exception ex)
        {
            Dlg.Show("Die Datenbank konnte nicht geöffnet werden:\n\n" + ex.Message,
                "StudioInventory", MessageBoxButton.OK, MessageBoxImage.Error);
            StartupUri = null;
            Shutdown(1);
            return;
        }

        InstanceLock.Acquire(Db.DataDir);
        // eigene Übersetzungen aus Projektordner\Localization (gilt auf allen Rechnern)
        try
        {
            Loc.DataTexts = Db.GetDataTexts;
            // ab 1.40.2: Sprach- und Hilfedateien primär im Programmordner (vom Setup installiert);
            // Dateien im Nutzerverzeichnis (Projektordner\Localization) haben Vorrang. Ohne Installation wie bisher nur dort.
            Loc.UseFolder(UserLocalizationFolder, ProgramLocalizationFolder);
            // eigene Skins (Projektordner\Skins), automatischer Wechsel hell/dunkel
            try { Services.SkinManager.Init(); } catch { }
            var flush = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(2) };
            flush.Tick += (_, _) => Loc.FlushMissing();
            flush.Start();
        }
        catch { /* Übersetzung bleibt bei den eingebauten Texten */ }
        BackupService.MigrateFolder();
        WarnAboutConflicts(Db.DataDir);
        // ab 1.40.2: keine Verweise auf alte/bisherige Ordner in den Einstellungen, nur Standard oder bewusst gewählte Ordner
        try { FolderCleanup.Run(); } catch { }
        InitFileLibrary();
        // Zweites Sicherungsziel: Dateien im Hintergrund abgleichen, wenn das Programm in Ruhe gestartet ist
        try { _ = SecondBackup.RunInBackground(TimeSpan.FromSeconds(45)); } catch { }

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { Loc.FlushMissing(); } catch { }
        if (Db != null && !SkipAutoBackup)
        {
            BackupService.AutoBackupOnExit();
            try { SecondBackup.OnExit(); } catch { }
            WebViewExporter.OnExit();
            PhoneCopy.OnExit();
        }
        InstanceLock.Release();
        SqliteConnection.ClearAllPools();
        base.OnExit(e);
    }

    /// <summary>Kommandozeilen-Schalter, mit dem das Setup die Demo-Daten anlegt.</summary>
    public const string DemoArg = "--demo-daten";

    /// <summary>Ordner Localization neben der EXE (vom Setup installiert).</summary>
    public static string ProgramLocalizationFolder => System.IO.Path.Combine(AppContext.BaseDirectory, "Localization");

    /// <summary>Ordner Localization im Nutzerverzeichnis (Projektordner) – eigene Sprachdateien, haben Vorrang.</summary>
    public static string UserLocalizationFolder => System.IO.Path.Combine(FileLibrary.ProjectRoot, "Localization");

    /// <summary>
    /// Vom Setup aufgerufen (nach Installation und Update): legt im Standard-Datenordner
    /// (%APPDATA%\StudioInventory\Data) die Demo-Daten an – nur wenn dort noch keine Datenbank liegt und kein
    /// eigener Datenordner (z. B. Synology Drive) gewählt ist. Vorhandene Daten werden nie verändert.
    /// </summary>
    private static void CreateDemoData()
    {
        try
        {
            DataLocation.MigrateOldDefault();
            if (DataLocation.Configured != null) return;
            var dir = DataLocation.DefaultDir;
            if (System.IO.File.Exists(System.IO.Path.Combine(dir, Database.DbFileName))) return;
            // ab 1.40.3: liegen dort schon Daten (Sicherungen, Bilder, Ablageordner), ist das Inventar nur noch nicht da – keine Demo-Daten
            if (DataLocation.HasExistingData(dir)) return;
            Db = new Database(dir);   // neue Datenbank: legt die Beispieldaten an
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Demo-Daten: " + ex.Message); }
        finally { SqliteConnection.ClearAllPools(); }
    }

    /// <summary>Datenordner ermitteln; ist ein gewählter Ordner (z. B. Synology Drive) nicht erreichbar, nachfragen.</summary>
    private static string ResolveDataDir()
    {
        DataLocation.MigrateOldDefault();
        var dir = DataLocation.Current;
        if (DataLocation.Configured != null && DataLocation.FindRenamed(dir) is string renamed)
        {
            DataLocation.Set(renamed);   // Ordner wurde umbenannt (z. B. alter Datenordnername → „Data“)
            dir = renamed;
        }
        while (DataLocation.Configured != null && !Directory.Exists(dir))
        {
            // Projektordner verschoben oder umbenannt? Erst selbst in der Nähe suchen.
            LegacyNames.FixConfiguredPath();
            if (DataLocation.Current is string found && Directory.Exists(found)) { dir = found; break; }

            var r = Dlg.Show(
                "Der Datenordner wurde nicht gefunden:\n" + dir + "\n\n" +
                "Wurde der Projektordner verschoben oder umbenannt, wähle ihn einfach neu aus. " +
                "Ist Synology Drive (bzw. das Netzlaufwerk) noch nicht verbunden, versuche es gleich noch einmal.\n\n" +
                "Ja = Ordner auswählen …\n" +
                "Nein = erneut versuchen\n" +
                "Abbrechen = App beenden",
                "StudioInventory – Datenordner", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
            if (r == MessageBoxResult.Cancel || r == MessageBoxResult.None) return null;
            if (r == MessageBoxResult.Yes && PickDataDir() is string picked)
            {
                DataLocation.Set(picked);
                dir = picked;
            }
        }
        return EnsureInventory(dir);
    }

    /// <summary>Neue Datenbank mit Demo-Daten anlegen? Nur im Standardordner, wenn dort gar keine Daten liegen.</summary>
    private static bool _seedDemo = true;

    /// <summary>
    /// Ab 1.40.3: Liegt im Datenordner keine inventar.db, wird nicht mehr stillschweigend ein neues Inventar (mit Demo-Daten)
    /// angelegt. Ist der Projektordner eingetragen, wird dessen Datenordner genommen. Deuten Sicherungen, Bilder oder
    /// Ablageordner auf vorhandene Daten hin (z. B. Umzug noch nicht fertig), wird nachgefragt.
    /// </summary>
    private static string EnsureInventory(string dir)
    {
        while (dir != null && !File.Exists(Path.Combine(dir, Database.DbFileName)))
        {
            // Projektordner statt Datenordner eingetragen?
            var sub = new[] { DataLocation.DataFolderName, LegacyNames.OldDataFolder }
                .Select(n => Path.Combine(dir, n))
                .FirstOrDefault(c => File.Exists(Path.Combine(c, Database.DbFileName)));
            if (sub != null)
            {
                DataLocation.Set(sub);
                return sub;
            }
            bool configuredNotEmpty = DataLocation.Configured != null && Directory.Exists(dir) &&
                                      Directory.EnumerateFileSystemEntries(dir).Any(e => !Path.GetFileName(e).Equals(InstanceLock.FileName, StringComparison.OrdinalIgnoreCase));
            if (!DataLocation.HasExistingData(dir) && !configuredNotEmpty)
            {
                // wirklich neu: Demo-Daten nur im Standardordner
                _seedDemo = DataLocation.IsDefault(dir);
                return dir;
            }
            var r = Dlg.Show(
                Loc.F("Im Datenordner liegt keine Inventar-Datenbank (inventar.db):\n{0}\n\n" +
                      "Dort liegen aber schon Daten (z. B. Sicherungen, Bilder oder Ablageordner). Wurde der Datenordner verschoben " +
                      "oder ist der Umzug bzw. die Synchronisation noch nicht fertig, dann Abbrechen wählen, die Datenbank " +
                      "dorthin kopieren und die App neu starten.\n\n" +
                      "Ja = Ordner mit der Datenbank auswählen …\n" +
                      "Nein = hier ein neues, leeres Inventar anlegen\n" +
                      "Abbrechen = App beenden", dir),
                "StudioInventory – Datenordner", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel);
            if (r == MessageBoxResult.No) { _seedDemo = false; return dir; }
            if (r != MessageBoxResult.Yes) return null;
            if (PickDataDir() is string picked)
            {
                DataLocation.Set(picked);
                dir = picked;
            }
        }
        return dir;
    }

    /// <summary>
    /// Ordnerauswahl für einen verschobenen Datenordner. Akzeptiert den Datenordner selbst oder den Projektordner,
    /// in dem er liegt (z. B. …\StudioInventory statt …\StudioInventory\Data). Liefert null, wenn nichts Passendes gewählt wurde.
    /// </summary>
    private static string PickDataDir()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Projektordner oder Datenordner von StudioInventory wählen" };
        if (dlg.ShowDialog() != true) return null;
        var chosen = dlg.FolderName;
        foreach (var cand in new[] { chosen, Path.Combine(chosen, DataLocation.DataFolderName), Path.Combine(chosen, LegacyNames.OldDataFolder) })
            if (File.Exists(Path.Combine(cand, "inventar.db"))) return cand;
        Dlg.Show("In diesem Ordner liegt keine Inventar-Datenbank (inventar.db).\n\nBitte den Projektordner (mit dem Unterordner „Data“) oder den Datenordner selbst wählen.",
            "StudioInventory – Datenordner", MessageBoxButton.OK, MessageBoxImage.Information);
        return null;
    }

    /// <summary>Warnt, wenn das Inventar gerade auf einem anderen Rechner (oder doppelt) geöffnet ist.</summary>
    private static bool CheckLock(string dataDir)
    {
        var info = InstanceLock.Read(dataDir);
        if (info == null) return true;

        if (info.IsThisMachine)
        {
            if (!InstanceLock.IsProcessAlive(info)) return true;   // verwaist (z. B. Absturz)
            return Dlg.Show("StudioInventory ist auf diesem Rechner bereits geöffnet.\n\nTrotzdem ein zweites Fenster öffnen?",
                "StudioInventory", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        if (info.IsStale) return true;

        var r = Dlg.Show(
            $"Das Inventar ist gerade auf dem Rechner „{info.Machine}“ geöffnet\n" +
            $"(seit {Fmt.DateAndTime(info.Started)}, zuletzt aktiv {info.LastSeen:HH:mm} Uhr).\n\n" +
            "Wenn auf beiden Rechnern gleichzeitig gearbeitet wird, legt die Synchronisation Konfliktkopien an " +
            "und Änderungen können verloren gehen. Bitte die App dort zuerst schließen und warten, bis die " +
            "Synchronisation abgeschlossen ist.\n\nTrotzdem öffnen?",
            "StudioInventory – bereits geöffnet", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        return r == MessageBoxResult.Yes;
    }

    private static void WarnAboutConflicts(string dataDir)
    {
        var conflicts = DataLocation.FindConflictCopies(dataDir);
        if (conflicts.Count == 0) return;
        var r = Dlg.Show(
            "Im Datenordner liegen Konfliktkopien der Datenbank:\n\n  " + string.Join("\n  ", conflicts) + "\n\n" +
            "Sie entstehen, wenn auf zwei Rechnern gleichzeitig gearbeitet wurde. Die App verwendet weiterhin „inventar.db“. " +
            "Änderungen, die nur in einer Konfliktkopie stehen, bitte von Hand übertragen und die Kopie danach löschen " +
            "oder umbenennen.\n\nDatenordner jetzt öffnen?",
            "StudioInventory – Synchronisationskonflikt", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (r == MessageBoxResult.Yes) Helpers.Shell.Open(dataDir);
    }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Dlg.Show("Es ist ein Fehler aufgetreten:\n\n" + e.Exception.Message,
            "StudioInventory", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }

    private static void DialogKeys(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Handled || sender is not Window w || w is MainWindow) return;
        bool esc = e.Key == System.Windows.Input.Key.Escape;
        bool ctrlW = e.Key == System.Windows.Input.Key.W && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0;
        if (!esc && !ctrlW) return;
        // Dialoge mit eigenem Abbrechen-Knopf: Esc löst diesen aus (WPF), damit seine Aufräumarbeiten laufen
        if (esc && HasCancelButton(w)) return;
        e.Handled = true;
        try { w.Close(); } catch (InvalidOperationException) { /* schließt bereits */ }
    }

    private static bool HasCancelButton(DependencyObject root)
    {
        if (root is System.Windows.Controls.Button { IsCancel: true, IsVisible: true }) return true;
        int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < n; i++)
            if (HasCancelButton(System.Windows.Media.VisualTreeHelper.GetChild(root, i))) return true;
        return false;
    }

    private static void FitToWorkArea(object sender, RoutedEventArgs e)
    {
        // nach einem Sprach-/Regionswechsel ohne Neustart: neue Fenster mit der aktuellen Region
        if (sender is Window lw && lw.Language.IetfLanguageTag != Fmt.Region) lw.Language = XmlLanguage.GetLanguage(Fmt.Region);
        if (sender is Window sw) Services.UiScale.ApplyTo(sw);
        if (sender is not Window w || w.WindowState != WindowState.Normal) return;
        var wa = SystemParameters.WorkArea;
        if (w.ActualHeight > wa.Height) { w.Height = wa.Height; }
        if (w.ActualWidth > wa.Width) { w.Width = wa.Width; }
        if (w.Top + w.Height > wa.Bottom) w.Top = Math.Max(wa.Top, wa.Bottom - w.Height);
        if (w.Top < wa.Top) w.Top = wa.Top;
        if (w.Left + w.Width > wa.Right) w.Left = Math.Max(wa.Left, wa.Right - w.Width);
    }

    /// <summary>Dateiablage: einmalig Kopien aus dem Datenordner übernehmen, dann neue Dateien in Manuals/Software ermitteln.</summary>
    private static void InitFileLibrary()
    {
        try
        {
            if (Db.GetMeta("library_migrated") != "1" && Directory.Exists(Db.FilesDir) && Directory.EnumerateFiles(Db.FilesDir, "*", SearchOption.AllDirectories).Any())
            {
                try { BackupService.Create("vor-dateiablage"); } catch { }
                LibraryMessage = FileLibrary.MigrateFromDataFolder() ?? "";
            }
            else if (Db.GetMeta("library_migrated") != "1")
                Db.SetMeta("library_migrated", "1");
            var organized = FileOrganizer.MigrateOnce();
            if (!string.IsNullOrEmpty(organized))
                LibraryMessage = string.IsNullOrEmpty(LibraryMessage) ? organized : LibraryMessage + "  ·  " + organized;
            if (Db.GetMeta("installers_127") != "1")
            {
                try { BackupService.Create("vor-installer-liste"); } catch { }
                var inst = Db.MigrateInstallerDocuments();
                if (inst > 0)
                {
                    var msg = $"{inst} weitere Installer in die Installer-Liste übernommen";
                    LibraryMessage = string.IsNullOrEmpty(LibraryMessage) ? msg : LibraryMessage + "  ·  " + msg;
                }
            }
            FileLibrary.Scan();
        }
        catch (Exception ex)
        {
            LibraryMessage = "Dateiablage konnte nicht geprüft werden: " + ex.Message;
        }
    }

    /// <summary>Hinweis vom Programmstart zur Dateiablage (Übernahme aus dem Datenordner).</summary>
    public static string LibraryMessage { get; set; } = "";
}
