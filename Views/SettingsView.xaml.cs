using System.Net.Http;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using StudioInventory.Helpers;
using StudioInventory.Models;
using StudioInventory.Services;

namespace StudioInventory.Views;

public partial class SettingsView : UserControl
{
    private bool _ready;

    public SettingsView()
    {
        InitializeComponent();
        BuildSkins();
        BuildFolders();
        BuildShops();
        _langReady = false;
        LanguageBox.ItemsSource = Loc.Languages.Select(l => new LangChoice(l.Code, l.Name)).ToList();
        var langs = Loc.Languages.ToList();
        LanguageBox.SelectedIndex = Math.Max(0, langs.FindIndex(l => l.Code == Loc.Current));
        var regions = new List<LangChoice> { new("", Loc.T("Automatisch (passend zur Sprache)")) };
        regions.AddRange(Fmt.Regions.Select(r => new LangChoice(r.Code, r.Name)));
        RegionBox.ItemsSource = regions;
        RegionBox.SelectedIndex = Math.Max(0, regions.FindIndex(r => r.Code == Loc.SavedRegion));
        LanguageStatus.Text = "Aktiv: " + Loc.Status;
        MissingInfo.Text = Loc.IsTranslating && Loc.MissingCount > 0 ? Loc.N(Loc.MissingCount, "{0} Text ohne Übersetzung notiert", "{0} Texte ohne Übersetzung notiert") : "";
        _langReady = true;

        UpdateDataInfo();
        AutoBackupBox.IsChecked = BackupService.Enabled;
        var keeps = new[] { 3, 5, 10, 20, 30, 50 };
        KeepBox.ItemsSource = keeps;
        KeepBox.SelectedItem = keeps.Contains(BackupService.Keep) ? BackupService.Keep : 10;
        UpdateBackupInfo();
        BuildSkinOptions();
        BuildBrand();
        ScaleBox.ItemsSource = UiScale.All.Select(a => new LangChoice(a.Id, Loc.T(a.Label))).ToList();
        ScaleBox.SelectedIndex = Array.FindIndex(UiScale.All, a => a.Id == UiScale.CurrentId);
        UpdateBackup2();
        SecondBackup.StateChanged += UpdateBackup2;
        Unloaded += (_, _) => SecondBackup.StateChanged -= UpdateBackup2;
        var intervals = new[] { 0, 3, 4, 6, 9, 12, 18, 24 }.Select(n => new IntervalOption(n)).ToList();
        StringsIntervalBox.ItemsSource = intervals;
        var cur = MaintenanceService.StringsDefaultMonths;
        StringsIntervalBox.SelectedItem = intervals.FirstOrDefault(o => o.Months == cur) ?? intervals.First(o => o.Months == 6);
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        AboutText.Text = $"StudioInventory {v?.Major}.{v?.Minor}.{v?.Build}\n" +
                         "Native Windows-App (WPF, .NET 8) mit lokaler SQLite-Datenbank.\n" +
                         "Online-Quellen: Reverb (Angebote/Fotos), ModularGrid (Eurorack), Produktseiten der Hersteller, Wikipedia/Wikimedia Commons als Rückfall.";

        UpdateReverbState();
        BuildUpdatePanel();
        BuildWebViewPanel();
        BuildPhonePanel();
        BuildPricePanel();
        BuildTelegramPanel();
        BuildSectionLinks();
        _ready = true;
    }

    // ------------------------------------------------------------ Reverb

    private void UpdateReverbState()
    {
        bool has = AppSettings.HasReverbToken;
        ReverbStateText.Text = has ? "Token gespeichert" : "kein Token";
        ReverbStateText.Foreground = has ? Brushes2.Success : Brushes2.Grey;
        ReverbState.BorderBrush = has ? Brushes2.Success : Brushes2.Grey;
        ReverbBox.Password = "";
        ReverbTestButton.IsEnabled = has;
    }

    private void SaveReverb_Click(object sender, RoutedEventArgs e)
    {
        var t = ReverbBox.Password.Trim();
        if (t.Length == 0) { ReverbMessage.Text = "Bitte den Token einfügen."; return; }
        AppSettings.ReverbToken = t;
        UpdateReverbState();
        ReverbMessage.Text = "Gespeichert. Tipp: „Verbindung testen“.";
    }

    private async void TestReverb_Click(object sender, RoutedEventArgs e)
    {
        var t = ReverbBox.Password.Trim().Length > 0 ? ReverbBox.Password.Trim() : AppSettings.ReverbToken;
        if (string.IsNullOrWhiteSpace(t)) { ReverbMessage.Text = "Kein Token vorhanden."; return; }
        ReverbTestButton.IsEnabled = false;
        ReverbMessage.Text = "Teste Verbindung …";
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await ReverbClient.TestTokenAsync(t, cts.Token);
            ReverbMessage.Text = "✓ Verbindung erfolgreich – der Token funktioniert.";
        }
        catch (ReverbException ex) { ReverbMessage.Text = "✗ " + ex.Message; }
        catch (HttpRequestException ex) { ReverbMessage.Text = "✗ Keine Verbindung: " + ex.Message; }
        catch (OperationCanceledException) { ReverbMessage.Text = "✗ Zeitüberschreitung."; }
        finally { ReverbTestButton.IsEnabled = AppSettings.HasReverbToken; }
    }

    private void RemoveReverb_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSettings.HasReverbToken) return;
        if (Dlg.Show("Gespeicherten Reverb-Token entfernen?", "Reverb", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        AppSettings.ReverbToken = "";
        UpdateReverbState();
        ReverbMessage.Text = "Token entfernt.";
    }

    private void ReverbSite_Click(object sender, RoutedEventArgs e) => Shell.Open("https://reverb.com/");

    private void OpenLog_Click(object sender, RoutedEventArgs e)
    {
        if (File.Exists(OnlineLog.FilePath)) Shell.Open(OnlineLog.FilePath);
        else Dlg.Show("Bisher wurden keine Fehler bei Online-Abfragen protokolliert.", "Online-Protokoll", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ------------------------------------------------------------ Datenordner / Synchronisation

    private void UpdateDataInfo()
    {
        bool isDefault = DataLocation.IsDefault(App.Db.DataDir);
        DataPath.Text = "Datenordner: " + App.Db.DataDir +
                        (isDefault ? "  (lokaler Standardordner)" : "") +
                        "\nDatenbank, importierte Bilder und Dokumente liegen dort.";
        SyncHint.Text = isDefault
            ? "Synchronisation mit einem anderen Rechner: einen Ordner in Synology Drive (oder OneDrive, Dropbox …) als Datenordner wählen. " +
              "Auf dem zweiten Rechner anschließend denselben Ordner auswählen."
            : "Dieser Ordner kann z. B. per Synology Drive synchronisiert werden. Die App bitte immer nur auf einem Rechner " +
              "gleichzeitig geöffnet haben und vor dem Start auf dem anderen Rechner die Synchronisation abwarten.";
        ResetDataDirButton.Visibility = isDefault ? Visibility.Collapsed : Visibility.Visible;

        var conflicts = DataLocation.FindConflictCopies(App.Db.DataDir);
        ConflictText.Visibility = conflicts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ConflictText.Text = conflicts.Count > 0
            ? "Achtung – Konfliktkopien im Datenordner: " + string.Join(", ", conflicts) +
              ". Änderungen daraus bei Bedarf von Hand übertragen, danach die Kopien löschen."
            : "";
    }

    // ------------------------------------------------------------ Skins

    private static System.Windows.Media.SolidColorBrush B(string hex) =>
        new((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex));

    private void BuildSkins()
    {
        SkinPanel.Children.Clear();
        foreach (var skin in SkinManager.Available)
        {
            bool active = skin.Id == SkinManager.Current;
            var preview = new Border { Width = 176, Height = 96, CornerRadius = new CornerRadius(8), Background = B(skin.Bg), ClipToBounds = true };
            var canvas = new Grid { Margin = new Thickness(10) };
            canvas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            canvas.ColumnDefinitions.Add(new ColumnDefinition());
            var side = new StackPanel();
            side.Children.Add(new Border { Height = 12, CornerRadius = new CornerRadius(3), Background = B(skin.Accent), Margin = new Thickness(0, 0, 6, 6) });
            for (int i = 0; i < 3; i++) side.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(2), Background = B(skin.Text), Opacity = 0.35, Margin = new Thickness(0, 0, 10, 6) });
            canvas.Children.Add(side);
            var card = new Border { Background = B(skin.Card), CornerRadius = new CornerRadius(5), Padding = new Thickness(8) };
            var lines = new StackPanel();
            lines.Children.Add(new Border { Height = 7, Width = 70, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2), Background = B(skin.Text), Margin = new Thickness(0, 0, 0, 7) });
            lines.Children.Add(new Border { Height = 5, Width = 90, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2), Background = B(skin.Text), Opacity = 0.45, Margin = new Thickness(0, 0, 0, 5) });
            lines.Children.Add(new Border { Height = 5, Width = 60, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2), Background = B(skin.Text), Opacity = 0.45, Margin = new Thickness(0, 0, 0, 9) });
            lines.Children.Add(new Border { Height = 12, Width = 46, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(3), Background = B(skin.Accent) });
            card.Child = lines;
            Grid.SetColumn(card, 1);
            canvas.Children.Add(card);
            preview.Child = canvas;

            var label = new StackPanel { Margin = new Thickness(2, 10, 2, 0) };
            var title = new TextBlock { Text = (active ? "✓ " : "") + skin.Name, FontSize = 14, FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            label.Children.Add(title);
            var desc = new TextBlock { Text = skin.Description, FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxWidth = 176 };
            desc.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            label.Children.Add(desc);

            var content = new StackPanel();
            content.Children.Add(preview);
            content.Children.Add(label);
            var frame = new Border { Child = content, Padding = new Thickness(8), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2),
                                     Margin = new Thickness(0, 0, 14, 10), Cursor = System.Windows.Input.Cursors.Hand, Background = System.Windows.Media.Brushes.Transparent,
                                     ToolTip = active ? "Aktiver Skin" : "Diesen Skin verwenden" };
            frame.SetResourceReference(Border.BorderBrushProperty, active ? "AccentBrush" : "CardBorderBrush");
            var id = skin.Id;
            frame.MouseLeftButtonUp += (_, _) =>
            {
                if (id == SkinManager.Current) return;
                SkinManager.Apply(id);
                MainWindow.Instance?.ReloadPage();
            };
            // Menü: als Vorlage für einen eigenen Skin, Datei-Skins bearbeiten bzw. Datei öffnen
            var cm = new ContextMenu();
            var sk = skin;
            var miEdit = new MenuItem { Header = Loc.T(sk.IsFile ? "Im Skin-Editor bearbeiten …" : "Als Vorlage für eigenen Skin …") };
            miEdit.Click += (_, _) => OpenSkinEditor(sk);
            cm.Items.Add(miEdit);
            if (sk.IsFile)
            {
                var miFile = new MenuItem { Header = Loc.T("Skin-Datei öffnen") };
                miFile.Click += (_, _) => Shell.Open(sk.File);
                cm.Items.Add(miFile);
            }
            frame.ContextMenu = cm;
            SkinPanel.Children.Add(frame);
        }
    }

    // ------------------------------------------------------------ Skin-Optionen (ab 1.28.0)

    private sealed record Choice(string Id, string Label) { public override string ToString() => Label; }

    private static ComboBox Combo(IEnumerable<Choice> items, string current, Action<string> changed, double width = 230)
    {
        var list = items.ToList();
        var cb = new ComboBox { Width = width, Height = 38, ItemsSource = list, VerticalAlignment = VerticalAlignment.Center };
        cb.SelectedItem = list.FirstOrDefault(c => c.Id == current) ?? list.First();
        cb.SelectionChanged += (_, _) => { if (cb.SelectedItem is Choice c) changed(c.Id); };
        return cb;
    }

    private static TextBlock Label(string text) => new()
    {
        Text = Loc.T(text), FontSize = 14.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0), MinWidth = 150
    };

    private void BuildSkinOptions()
    {
        SkinOptions.Children.Clear();
        var skins = SkinManager.Available.Select(k => new Choice(k.Id, Loc.T(k.Name))).ToList();

        // Akzentfarbe
        var row1 = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        row1.Children.Add(Label("Akzentfarbe"));
        var acc = SkinManager.AccentOption;
        var mode = acc == "windows" ? "windows" : acc.StartsWith('#') ? "own" : "";
        var hex = new TextBox { Width = 110, Height = 38, Text = acc.StartsWith('#') ? acc : SkinManager.Hex(SkinManager.WindowsAccent()), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = mode == "own" ? Visibility.Visible : Visibility.Collapsed };
        var swatches = new WrapPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), Visibility = hex.Visibility };
        foreach (var c in new[] { "#34D3BA", "#2A9DF4", "#7C5CFF", "#FF4FB3", "#E5534B", "#E8913A", "#F5C518", "#4CAF50", "#9E9E9E" })
        {
            var sw = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Margin = new Thickness(0, 0, 6, 0), Cursor = System.Windows.Input.Cursors.Hand,
                Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(c), ToolTip = c };
            var col = c;
            sw.MouseLeftButtonUp += (_, _) => { hex.Text = col; SkinManager.AccentOption = col; MainWindow.Instance?.ReloadPage(); };
            swatches.Children.Add(sw);
        }
        hex.LostFocus += (_, _) => { if (SkinManager.TryColor(hex.Text, out var cc)) { SkinManager.AccentOption = SkinManager.Hex(cc); MainWindow.Instance?.ReloadPage(); } };
        row1.Children.Add(Combo(new[] { new Choice("", Loc.T("Wie der Skin")), new Choice("windows", Loc.T("Windows-Akzentfarbe")), new Choice("own", Loc.T("Eigene Farbe")) }, mode, id =>
        {
            hex.Visibility = swatches.Visibility = id == "own" ? Visibility.Visible : Visibility.Collapsed;
            SkinManager.AccentOption = id == "own" ? (SkinManager.TryColor(hex.Text, out var cc) ? SkinManager.Hex(cc) : "#34D3BA") : id;
            MainWindow.Instance?.ReloadPage();
        }));
        row1.Children.Add(hex);
        row1.Children.Add(swatches);
        SkinOptions.Children.Add(row1);

        // automatisch hell/dunkel
        var row2 = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        row2.Children.Add(Label("Automatisch wechseln"));
        var lightBox = Combo(skins, SkinManager.AutoLight, id => SkinManager.AutoLight = id, 190);
        var darkBox = Combo(skins, SkinManager.AutoDark, id => SkinManager.AutoDark = id, 190);
        var pair = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0), Visibility = SkinManager.AutoMode.Length > 0 ? Visibility.Visible : Visibility.Collapsed };
        pair.Children.Add(new TextBlock { Text = Loc.T("hell:"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        pair.Children.Add(lightBox);
        pair.Children.Add(new TextBlock { Text = Loc.T("dunkel:"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 6, 0) });
        pair.Children.Add(darkBox);
        row2.Children.Add(Combo(new[]
        {
            new Choice("", Loc.T("Aus")), new Choice("windows", Loc.T("Wie Windows (hell/dunkel)")),
            new Choice("time", Loc.F("Nach Uhrzeit (hell {0}–{1} Uhr)", SkinManager.LightFrom, SkinManager.LightTo))
        }, SkinManager.AutoMode, id => { pair.Visibility = id.Length > 0 ? Visibility.Visible : Visibility.Collapsed; SkinManager.AutoMode = id; BuildSkins(); }));
        row2.Children.Add(pair);
        SkinOptions.Children.Add(row2);

        // Dekor und Schrift
        var row3 = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        row3.Children.Add(Label("Dekor"));
        row3.Children.Add(Combo(SkinManager.Decors.Select(d => new Choice(d.Id, Loc.T(d.Label))), SkinManager.DecorOption, id => SkinManager.DecorOption = id));
        var fl = Label("Schrift");
        fl.Margin = new Thickness(28, 0, 14, 0);
        fl.MinWidth = 0;
        row3.Children.Add(fl);
        row3.Children.Add(Combo(SkinManager.Fonts.Select(f => new Choice(f, f.Length == 0 ? Loc.T("Standard (Segoe UI Variable)") : f)), SkinManager.FontOption, id => SkinManager.FontOption = id));
        SkinOptions.Children.Add(row3);

        var row4 = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
        var create = new Button { Style = (Style)FindResource("SecondaryButton"), Tag = "\uE790", Content = Loc.T("Eigenen Skin erstellen …"), Margin = new Thickness(0, 0, 10, 0) };
        create.Click += (_, _) => OpenSkinEditor(SkinManager.Find(SkinManager.Current));
        row4.Children.Add(create);
        var folder = new Button { Style = (Style)FindResource("SecondaryButton"), Tag = "\uE8B7", Content = Loc.T("Ordner Skins öffnen") };
        folder.Click += (_, _) =>
        {
            var dir = SkinManager.SkinDir;
            if (dir == null) return;
            System.IO.Directory.CreateDirectory(dir);
            SkinManager.SaveFile("_Beispiel", "Vorlage – Datei kopieren, umbenennen und Farben ändern", "StudioTeal",
                new Dictionary<string, string> { ["Akzent"] = "#FF8A3D", ["Hintergrund"] = "#0B1220", ["Seitenleiste"] = "#0D1526", ["Karten"] = "#121C30" });
            Shell.Open(dir);
        };
        row4.Children.Add(folder);
        row4.Children.Add(new TextBlock { Text = Loc.T("Rechtsklick auf einen Skin: als Vorlage verwenden oder bearbeiten."), Style = (Style)FindResource("Muted"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) });
        SkinOptions.Children.Add(row4);
    }

    private void OpenSkinEditor(Skin from)
    {
        var w = new SkinEditorWindow(from) { Owner = Window.GetWindow(this) };
        w.ShowDialog();
        MainWindow.Instance?.ReloadPage();
    }

    private void BuildBrand()
    {
        BrandPanel.Children.Clear();
        TextBox Box(string val, double w) => new() { Text = val, Width = w, Height = 38, VerticalAlignment = VerticalAlignment.Center };
        var name = Box(SkinManager.HasOwnBrand ? SkinManager.BrandName : "", 260);
        name.Tag = "Fred Urb";
        var sub = Box(App.Db.GetMeta("brand_sub") ?? "", 260);
        sub.Tag = "Studio Inventar";
        var shortBox = Box(SkinManager.BrandShort, 70);
        shortBox.MaxLength = 3;
        var r1 = new WrapPanel();
        r1.Children.Add(Label("Studioname"));
        r1.Children.Add(name);
        var l2 = Label("Untertitel"); l2.Margin = new Thickness(24, 0, 14, 0); l2.MinWidth = 0;
        r1.Children.Add(l2);
        r1.Children.Add(sub);
        var l3 = Label("Kürzel"); l3.Margin = new Thickness(24, 0, 14, 0); l3.MinWidth = 0;
        r1.Children.Add(l3);
        r1.Children.Add(shortBox);
        BrandPanel.Children.Add(r1);
        void Save()
        {
            SkinManager.BrandName = name.Text;
            SkinManager.BrandSub = sub.Text;
            SkinManager.BrandShort = shortBox.Text;
            SkinManager.NotifyChanged();
        }
        foreach (var tb in new[] { name, sub, shortBox }) tb.LostFocus += (_, _) => Save();

        var r2 = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        r2.Children.Add(Label("Logo"));
        var pick = new Button { Style = (Style)FindResource("SecondaryButton"), Tag = "\uE8B9", Content = Loc.T("Logo wählen …"), Margin = new Thickness(0, 0, 10, 0) };
        pick.Click += (_, _) =>
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = Loc.T("Logo wählen"), Filter = Loc.T("Bilder|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Alle Dateien|*.*") };
            if (dlg.ShowDialog() != true) return;
            try { SkinManager.SetBrandLogo(dlg.FileName); BuildBrand(); }
            catch (Exception ex) { Dlg.Show(Window.GetWindow(this), "Das Logo konnte nicht übernommen werden:\n" + ex.Message, "Logo", MessageBoxButton.OK, MessageBoxImage.Warning); }
        };
        r2.Children.Add(pick);
        if (SkinManager.BrandLogo != null)
        {
            var rm = new Button { Style = (Style)FindResource("SecondaryButton"), Tag = "\uE74D", Content = Loc.T("Logo entfernen"), Margin = new Thickness(0, 0, 10, 0) };
            rm.Click += (_, _) => { SkinManager.SetBrandLogo(null); BuildBrand(); };
            r2.Children.Add(rm);
            r2.Children.Add(new TextBlock { Text = System.IO.Path.GetFileName(SkinManager.BrandLogo), Style = (Style)FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center });
        }
        else r2.Children.Add(new TextBlock { Text = Loc.T("Ohne Logo zeigt die Seitenleiste das Kürzel, ohne Kürzel das DoeKlong-Symbol."), Style = (Style)FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center });
        BrandPanel.Children.Add(r2);

        var r3 = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        r3.Children.Add(Label("PDF-Farben"));
        r3.Children.Add(Combo(new[] { new Choice("", Loc.T("Standard (Teal)")), new Choice("skin", Loc.T("Akzentfarbe des Skins")) },
            App.Db.GetMeta("pdf_accent") ?? "", id => App.Db.SetMeta("pdf_accent", id), 260));
        r3.Children.Add(new TextBlock { Text = Loc.T("Überschriften, Linien und Tabellenköpfe der Berichte; helle Farben werden für den Druck abgedunkelt."), Style = (Style)FindResource("Muted"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0), TextWrapping = TextWrapping.Wrap, MaxWidth = 520 });
        BrandPanel.Children.Add(r3);
    }

    // ------------------------------------------------------------ Rechnungen

    private void InvoicesNow_Click(object sender, RoutedEventArgs e)
    {
        if (!InvoiceService.FolderExists)
        {
            Dlg.Show(Window.GetWindow(this), "Der Rechnungsordner existiert nicht:\n" + InvoiceService.Folder +
                "\n\nBitte unter „Ablageordner“ einen Ordner wählen.", "Rechnungen", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var w = new InvoiceImportWindow(InvoiceService.FindNew()) { Owner = Window.GetWindow(this) };
        w.ShowDialog();
    }

    private void ChangeDataDir_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog
        {
            Title = Loc.T("Neuen Datenordner wählen (z. B. ein Ordner in Synology Drive)"),
            InitialDirectory = Path.GetDirectoryName(App.Db.DataDir.TrimEnd('\\')) ?? "",
        };
        if (dlg.ShowDialog() != true) return;
        SwitchTo(dlg.FolderName);
    }

    private void ResetDataDir_Click(object sender, RoutedEventArgs e) => SwitchTo(DataLocation.DefaultDir);

    /// <summary>
    /// Ab 1.40.3: Datenordner samt Inhalt (und den Ablageordnern daneben) an einen beliebigen Ort verschieben.
    /// Der Umzug läuft beim Neustart, bevor die Datenbank geöffnet wird.
    /// </summary>
    private void MoveDataDir_Click(object sender, RoutedEventArgs e)
    {
        const string title = "Datenordner verschieben";
        var current = Path.GetFullPath(App.Db.DataDir).TrimEnd('\\');
        var oldProject = Path.GetDirectoryName(current) ?? current;
        var dlg = new Microsoft.Win32.OpenFolderDialog
        {
            Title = Loc.T("Neuen Ort für den Projektordner wählen (darin entstehen Data, Rechnungen, Manuals …)"),
            InitialDirectory = Path.GetDirectoryName(oldProject) ?? "",
        };
        if (dlg.ShowDialog() != true) return;
        var targetProject = Path.GetFullPath(dlg.FolderName).TrimEnd('\\');
        var newData = DataMove.NewDataDir(current, targetProject);

        if (string.Equals(targetProject, oldProject, StringComparison.OrdinalIgnoreCase) ||
            DataMove.IsInside(targetProject, current) ||
            DataMove.CompanionFolders.Any(n => DataMove.IsInside(targetProject, Path.Combine(oldProject, n))))
        {
            Dlg.Show("Das Ziel darf nicht der bisherige Ordner sein und nicht darin liegen.", title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (File.Exists(Path.Combine(newData, Data.Database.DbFileName)))
        {
            Dlg.Show(Loc.F("Im Ziel liegt bereits eine Inventar-Datenbank:\n{0}\n\nUm diese zu nutzen oder zu überschreiben, „Datenordner ändern …“ verwenden.", newData),
                title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var folders = new List<string> { Path.GetFileName(current) };
        folders.AddRange(DataMove.CompanionFolders.Where(n => Directory.Exists(Path.Combine(oldProject, n))));
        if (Dlg.Show(
                Loc.F("Der Datenordner wird samt Inhalt verschoben:\n\nvon  {0}\nnach  {1}\n\nMit verschoben werden: {2}\n\n" +
                      "Dateien, die am Ziel schon liegen, werden nicht überschrieben. Die App startet neu und verschiebt die Daten, " +
                      "bevor sie das Inventar öffnet. Auf einem zweiten Rechner danach unter „Datenordner ändern …“ den neuen Ordner wählen.\n\nFortfahren?",
                    oldProject, targetProject, string.Join(", ", folders)),
                title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try { BackupService.Create("vor-umzug"); } catch { }
        DataMove.Schedule(current, targetProject);
        App.SkipAutoBackup = true;   // beim Beenden nichts mehr in den alten Ordner schreiben
        DataLocation.Restart();
    }

    private void SwitchTo(string target)
    {
        const string title = "Datenordner ändern";
        target = Path.GetFullPath(target).TrimEnd('\\');
        // Projektordner gewählt (mit Unterordner Data)? Dann dessen Datenordner nehmen.
        if (!File.Exists(Path.Combine(target, Data.Database.DbFileName)) &&
            File.Exists(Path.Combine(target, DataLocation.DataFolderName, Data.Database.DbFileName)))
            target = Path.Combine(target, DataLocation.DataFolderName);
        var current = Path.GetFullPath(App.Db.DataDir).TrimEnd('\\');
        if (string.Equals(target, current, StringComparison.OrdinalIgnoreCase))
        {
            Dlg.Show("Das ist bereits der aktuelle Datenordner.", title, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (target.StartsWith(current + "\\", StringComparison.OrdinalIgnoreCase) || current.StartsWith(target + "\\", StringComparison.OrdinalIgnoreCase))
        {
            Dlg.Show("Der neue Datenordner darf nicht innerhalb des bisherigen liegen (und umgekehrt).", title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var targetDb = Path.Combine(target, Data.Database.DbFileName);
        bool overwrite = false;
        if (File.Exists(targetDb))
        {
            int n = Data.Database.CountDevicesIn(targetDb);
            if (n < 0)
            {
                Dlg.Show("Im Ordner liegt eine inventar.db, die nicht gelesen werden konnte.\n" +
                                "Ist die Synchronisation schon abgeschlossen?", title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var lockInfo = InstanceLock.Read(target);
            bool openElsewhere = lockInfo != null && !lockInfo.IsThisMachine && !lockInfo.IsStale;
            string lockNote = openElsewhere ? "\n\n" + Loc.F("Hinweis: Das Inventar ist gerade auf „{0}“ geöffnet.", lockInfo.Machine) : "";
            // ab 1.40.2: vorhandene Daten nutzen oder mit dem aktuellen Inventar überschreiben
            // ab 1.40.3: nur Demo-Daten im Ziel? Dann ausdrücklich darauf hinweisen und „Überschreiben“ vorschlagen
            bool demoOnly = Data.Database.IsDemoOnly(targetDb);
            var choice = Dlg.Show(
                (demoOnly
                    ? Loc.F("In diesem Ordner liegen nur die Demo-Daten ({0} Geräte):\n\n{1}\n\nUm dein Inventar dorthin zu übernehmen, „Nein“ (überschreiben) wählen.", n, target)
                    : Loc.F("In diesem Ordner liegen bereits Daten – ein Inventar mit {0} Geräten:\n\n{1}", n, target)) + lockNote + "\n\n" +
                Loc.T("Ja = die vorhandenen Daten nutzen (das aktuelle Inventar wird nicht übernommen, bleibt aber im bisherigen Ordner erhalten)\n" +
                      "Nein = die vorhandenen Daten mit dem aktuellen Inventar überschreiben\n" +
                      "Abbrechen = nichts ändern") + "\n\n" + Loc.T("Die App startet danach neu."),
                title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question, demoOnly ? MessageBoxResult.No : MessageBoxResult.Cancel);
            if (choice == MessageBoxResult.Yes)
            {
                DataLocation.Set(target);
                DataLocation.Restart();
                return;
            }
            if (choice != MessageBoxResult.No) return;
            if (openElsewhere)
            {
                Dlg.Show(Loc.F("Das Inventar in diesem Ordner ist gerade auf „{0}“ geöffnet und kann nicht überschrieben werden. Bitte die App dort zuerst schließen.", lockInfo.Machine),
                    title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (Dlg.Show(
                    Loc.F("Das Inventar in diesem Ordner ({0} Geräte) wirklich mit dem aktuellen Inventar überschreiben?\n\n" +
                          "Die bisherige Datenbank wird vorher im Unterordner „Backups“ dieses Ordners gesichert.", n),
                    title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            overwrite = true;
        }

        if (!overwrite && Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any() &&
            Dlg.Show("Der gewählte Ordner ist nicht leer. Empfohlen ist ein eigener, leerer Ordner, z. B.\n" +
                            Path.Combine(target, DataLocation.DataFolderName) + "\n\nTrotzdem diesen Ordner verwenden?",
                            title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;

        if (Dlg.Show(
                "Das Inventar (Datenbank, Bilder und Dokumente) wird kopiert nach:\n\n" + target + "\n\n" +
                "Der bisherige Ordner bleibt als Sicherung unverändert erhalten. Die App startet danach neu.\n\nFortfahren?",
                title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

        try
        {
            Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
            if (overwrite) MoveExistingDbToBackups(target);
            App.Db.CopyDataTo(target);
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            Dlg.Show("Das Kopieren ist fehlgeschlagen:\n\n" + ex.Message + "\n\nDer bisherige Datenordner wird weiter verwendet.",
                title, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        Mouse.OverrideCursor = null;
        DataLocation.Set(target);
        Dlg.Show("Fertig. Das Inventar liegt jetzt in:\n" + target + "\n\n" +
                        "Auf dem zweiten Rechner nach der Synchronisation unter Einstellungen → „Datenordner ändern …“ denselben Ordner wählen.",
                        title, MessageBoxButton.OK, MessageBoxImage.Information);
        DataLocation.Restart();
    }

    /// <summary>Vor dem Überschreiben: vorhandene Datenbank des Zielordners nach Backups verschieben (mit Zeitstempel).</summary>
    private static void MoveExistingDbToBackups(string target)
    {
        var backups = Path.Combine(target, BackupService.FolderName);
        Directory.CreateDirectory(backups);
        var stamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
        var db = Path.Combine(target, Data.Database.DbFileName);
        File.Move(db, Path.Combine(backups, $"inventar_vor-ueberschreiben_{stamp}.db"));
        foreach (var ext in new[] { "-wal", "-shm" })
        {
            var f = db + ext;
            if (File.Exists(f)) File.Move(f, Path.Combine(backups, $"inventar_vor-ueberschreiben_{stamp}.db{ext}"));
        }
    }

    private void StringsInterval_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || StringsIntervalBox.SelectedItem is not IntervalOption o) return;
        MaintenanceService.StringsDefaultMonths = o.Months;
    }

    // ------------------------------------------------------------ Sicherung

    private void UpdateBackupInfo()
    {
        var list = BackupService.List();
        BackupInfo.Text = list.Count == 0
            ? "Noch keine Sicherung vorhanden."
            : Loc.F("Letzte Sicherung: {0} Uhr", Fmt.DateAndTime(list[0].Created)) + "  ·  " + Loc.N(list.Count, "{0} Sicherung im Ordner „{1}“", "{0} Sicherungen im Ordner „{1}“", BackupService.FolderName);
    }

    private void AutoBackup_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        BackupService.Enabled = AutoBackupBox.IsChecked == true;
    }

    private void Keep_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || KeepBox.SelectedItem is not int n) return;
        BackupService.Keep = n;
        BackupService.Prune();
        UpdateBackupInfo();
    }

    private void BackupNow_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var f = BackupService.Create("manuell");
            UpdateBackupInfo();
            Dlg.Show("Sicherung erstellt:\n" + f, "Sicherung", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            Dlg.Show("Die Sicherung ist fehlgeschlagen:\n\n" + ex.Message, "Sicherung", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("Sicherung zum Wiederherstellen auswählen"),
            Filter = Loc.T("Inventar-Sicherung|*.db"),
            InitialDirectory = Directory.Exists(BackupService.Folder) ? BackupService.Folder : App.Db.DataDir
        };
        if (dlg.ShowDialog() != true) return;
        if (string.Equals(Path.GetFullPath(dlg.FileName), Path.GetFullPath(App.Db.DbPath), StringComparison.OrdinalIgnoreCase))
        {
            Dlg.Show("Das ist die aktuell verwendete Datenbank.", "Wiederherstellen", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        int n = Data.Database.CountDevicesIn(dlg.FileName);
        if (n < 0)
        {
            Dlg.Show("Die gewählte Datei ist keine gültige Inventar-Datenbank.", "Wiederherstellen", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var when = File.GetLastWriteTime(dlg.FileName);
        if (Dlg.Show(
                $"Sicherung vom {Fmt.DateAndTime(when)} Uhr mit {n} Geräten wiederherstellen?\n\n" +
                "Der aktuelle Stand wird vorher als Sicherung „vor Wiederherstellung“ abgelegt und kann so zurückgeholt werden.\n\n" +
                "Die App startet danach neu.",
                "Wiederherstellen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try
        {
            BackupService.Restore(dlg.FileName);
        }
        catch (Exception ex)
        {
            Dlg.Show("Die Wiederherstellung ist fehlgeschlagen:\n\n" + ex.Message, "Wiederherstellen", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        App.SkipAutoBackup = true;
        DataLocation.Restart();
    }

    private void OpenBackupFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(BackupService.Folder);
        Shell.Open(BackupService.Folder);
    }

    private void Scale_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || ScaleBox.SelectedItem is not LangChoice c) return;
        UiScale.Set(c.Code);
    }

    // ------------------------------------------------------------ Zweites Sicherungsziel

    private void UpdateBackup2()
    {
        bool on = SecondBackup.Configured;
        bool was = _ready;
        _ready = false;
        Backup2FilesBox.IsChecked = SecondBackup.IncludeFiles;
        _ready = was;
        Backup2Path.Text = on ? Loc.F("Ziel auf diesem Rechner: {0}", SecondBackup.RootFolder) : Loc.T("Kein zweites Ziel eingestellt.");
        Backup2FilesBox.IsEnabled = on;
        Backup2NowButton.IsEnabled = on && !SecondBackup.Running;
        Backup2OpenButton.IsEnabled = on;
        Backup2OffButton.IsEnabled = on;
        if (!on) { Backup2Info.Text = ""; return; }
        if (SecondBackup.Running) { Backup2Info.Text = Loc.T("Sicherung läuft …"); Backup2Info.Foreground = (System.Windows.Media.Brush)FindResource("TextMutedBrush"); return; }
        var result = SecondBackup.LastResultText;
        var last = SecondBackup.LastSuccess is DateTime d ? Loc.F("Letzte Sicherung: {0} Uhr", Fmt.DateAndTime(d)) : Loc.T("Noch keine Sicherung vorhanden.");
        Backup2Info.Text = string.Join("  ·  ", new[] { last, result }.Where(x => !string.IsNullOrWhiteSpace(x)));
        Backup2Info.Foreground = (System.Windows.Media.Brush)FindResource(SecondBackup.LastFailed || SecondBackup.Overdue ? "WarningBrush" : "TextMutedBrush");
    }

    private void Backup2Choose_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = Loc.T("Zweites Sicherungsziel wählen (z. B. externe Platte)") };
        if (SecondBackup.Configured && Directory.Exists(SecondBackup.Target)) dlg.InitialDirectory = SecondBackup.Target;
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
        var dir = dlg.FolderName;
        // nicht in den Projekt- bzw. Synchronisationsordner sichern – das wäre kein zweites Ziel
        var full = Path.GetFullPath(dir).TrimEnd('\\') + "\\";
        var project = Path.GetFullPath(FileLibrary.ProjectRoot).TrimEnd('\\') + "\\";
        if (full.StartsWith(project, StringComparison.OrdinalIgnoreCase) || project.StartsWith(full, StringComparison.OrdinalIgnoreCase))
        {
            Dlg.Show(Window.GetWindow(this), "Das Ziel darf nicht im Projektordner liegen (und ihn nicht enthalten) – bitte einen Ordner auf einem anderen Laufwerk wählen, z. B. einer externen Platte.",
                "Zweites Sicherungsziel", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        SecondBackup.Target = dir;
        UpdateBackup2();
        var r = Dlg.Show(Window.GetWindow(this), "Jetzt die erste Sicherung starten? Beim ersten Mal werden alle Dateien kopiert – das kann je nach Größe der Ablageordner dauern und läuft im Hintergrund.",
            "Zweites Sicherungsziel", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (r == MessageBoxResult.Yes) _ = SecondBackup.RunInBackground(notify: true);
    }

    private void Backup2Now_Click(object sender, RoutedEventArgs e) => _ = SecondBackup.RunInBackground(notify: true);

    private void Backup2Open_Click(object sender, RoutedEventArgs e)
    {
        if (Directory.Exists(SecondBackup.RootFolder)) Shell.Open(SecondBackup.RootFolder);
        else if (Directory.Exists(SecondBackup.Target)) Shell.Open(SecondBackup.Target);
        else Dlg.Show(Window.GetWindow(this), "Ziel nicht erreichbar – ist das Laufwerk angeschlossen?", "Zweites Sicherungsziel", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void Backup2Off_Click(object sender, RoutedEventArgs e)
    {
        SecondBackup.Cancel();
        SecondBackup.Target = "";
        UpdateBackup2();
    }

    private void Backup2Files_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        SecondBackup.IncludeFiles = Backup2FilesBox.IsChecked == true;
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e) => Shell.Open(App.Db.DataDir);
    private void DataQuality_Click(object sender, RoutedEventArgs e) => DataQualityWindow.Open();
    private void Stats_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.Navigate(MainWindow.Page.Statistics);

    // ------------------------------------------------------------ Sprache

    private sealed record LangChoice(string Code, string Name) { public override string ToString() => Name; }

    private bool _langReady;

    private void ReloadLanguage_Click(object sender, RoutedEventArgs e)
    {
        Loc.FlushMissing();
        Loc.Reload();
        Dispatcher.BeginInvoke(new Action(() => MainWindow.Rebuild(MainWindow.Page.Settings)));
    }

    private void OpenLanguageFolder_Click(object sender, RoutedEventArgs e)
    {
        Loc.FlushMissing();
        var dir = Loc.EditDir ?? App.UserLocalizationFolder;
        System.IO.Directory.CreateDirectory(dir);
        Shell.Open(dir);
    }

    /// <summary>Sprache oder Region gewählt: sofort umschalten, Hauptfenster baut sich neu auf (kein Neustart).</summary>
    private void Language_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_langReady || LanguageBox.SelectedItem is not LangChoice lang || RegionBox.SelectedItem is not LangChoice region) return;
        if (lang.Code == Loc.Current && region.Code == Loc.SavedRegion) return;
        _langReady = false;
        Loc.Switch(lang.Code, region.Code);
        Dispatcher.BeginInvoke(new Action(() => MainWindow.Rebuild(MainWindow.Page.Settings)));
    }

    // ------------------------------------------------------------ Shops

    private void BuildShops()
    {
        ShopList.Children.Clear();
        var shops = Shops.All();
        foreach (var shop in shops.ToList())
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var s = shop;
            var fav = new CheckBox { IsChecked = shop.Favorite, ToolTip = "Favorit", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            fav.Click += (_, _) => { s.Favorite = fav.IsChecked == true; Shops.Save(shops); };
            g.Children.Add(fav);

            var name = new TextBlock { Text = shop.Name, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            Grid.SetColumn(name, 1);
            g.Children.Add(name);

            var status = shop.TestOk switch
            {
                true => "✓ " + Loc.T("Abruf getestet") + (string.IsNullOrEmpty(shop.TestedAt) ? "" : " " + shop.TestedAt),
                false => "✗ " + Loc.T("Abruf fehlgeschlagen") + (string.IsNullOrEmpty(shop.TestedAt) ? "" : " " + shop.TestedAt),
                _ => Loc.T("nicht getestet")
            };
            var info = new TextBlock
            {
                Text = shop.Domain + "  ·  " + status, Style = (Style)FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 12, 0), ToolTip = shop.TestSummary
            };
            if (shop.TestOk == false) info.Foreground = (System.Windows.Media.Brush)FindResource("DangerBrush");
            Grid.SetColumn(info, 2);
            g.Children.Add(info);

            var acts = new StackPanel { Orientation = Orientation.Horizontal };
            var test = new Button { Style = (Style)FindResource("SecondaryButton"), Content = "Testen", ToolTip = "Abruf mit dem gespeicherten Produktlink prüfen" };
            test.Click += (_, _) => EditShop(s, true);
            var edit = new Button { Style = (Style)FindResource("IconButton"), Content = "\uE70F", ToolTip = "Bearbeiten", Margin = new Thickness(6, 0, 0, 0) };
            edit.Click += (_, _) => EditShop(s, false);
            var del = new Button { Style = (Style)FindResource("IconButton"), Content = "\uE74D", ToolTip = "Shop entfernen", Margin = new Thickness(4, 0, 0, 0) };
            del.Click += (_, _) =>
            {
                if (Dlg.Show(Window.GetWindow(this), Loc.F("Shop „{0}“ entfernen?", s.Name), "Shops", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                shops.Remove(s);
                Shops.Save(shops);
                BuildShops();
            };
            acts.Children.Add(test);
            acts.Children.Add(edit);
            acts.Children.Add(del);
            Grid.SetColumn(acts, 3);
            g.Children.Add(acts);
            ShopList.Children.Add(g);
        }
    }

    private void EditShop(Shop shop, bool runTest)
    {
        var w = new ShopEditWindow(shop, runTest && !string.IsNullOrWhiteSpace(shop.TestUrl)) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) Shops.Save(Shops.All());
        BuildShops();
    }

    private void AddShop_Click(object sender, RoutedEventArgs e)
    {
        var w = new ShopEditWindow { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true || w.Result == null) return;
        var list = Shops.All();
        list.Add(w.Result);
        Shops.Save(list);
        BuildShops();
    }

    // ------------------------------------------------------------ Ablageordner

    private void BuildFolders()
    {
        FolderList.Children.Clear();
        foreach (var kind in new[] { FileLibrary.KindInvoices, FileLibrary.KindManuals, FileLibrary.KindSoftware, FileLibrary.KindPresets, FileLibrary.KindSamples, FileLibrary.KindFirmware, FileLibrary.KindDrivers })
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(new TextBlock { Text = kind, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var folder = FileLibrary.FolderFor(kind);
            var path = new TextBlock
            {
                Text = folder + (Directory.Exists(folder) ? "" : "  " + Loc.T("(noch nicht vorhanden)")) + (FileLibrary.IsDefault(kind) ? "" : "  ·  " + Loc.T("eigener Ordner")),
                Style = (Style)FindResource("Muted"), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = folder, Margin = new Thickness(0, 0, 12, 0)
            };
            Grid.SetColumn(path, 1);
            g.Children.Add(path);
            var acts = new StackPanel { Orientation = Orientation.Horizontal };
            var change = new Button { Style = (Style)FindResource("SecondaryButton"), Content = "Ändern …" };
            var k = kind;
            change.Click += (_, _) =>
            {
                var dlg = new Microsoft.Win32.OpenFolderDialog { Title = Loc.F("{0}-Ordner wählen", k) };
                var cur = FileLibrary.FolderFor(k);
                if (Directory.Exists(cur)) dlg.InitialDirectory = cur;
                if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
                FileLibrary.SetFolder(k, dlg.FolderName);
                BuildFolders();
            };
            acts.Children.Add(change);
            var open = new Button { Style = (Style)FindResource("IconButton"), Content = "\uE838", ToolTip = "Ordner öffnen", Margin = new Thickness(6, 0, 0, 0) };
            open.Click += (_, _) => { var f = FileLibrary.FolderFor(k); Directory.CreateDirectory(f); Shell.Open(f); };
            acts.Children.Add(open);
            if (!FileLibrary.IsDefault(kind))
            {
                var reset = new Button { Style = (Style)FindResource("LinkButton"), Content = "Standard", Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = FileLibrary.DefaultFolder(kind) };
                reset.Click += (_, _) => { FileLibrary.SetFolder(k, null); BuildFolders(); };
                acts.Children.Add(reset);
            }
            Grid.SetColumn(acts, 2);
            g.Children.Add(acts);
            FolderList.Children.Add(g);
        }
    }
}

/// <summary>Eintrag für Auswahllisten mit Monatsangabe (Anzeige über ToString, passt zur eigenen ComboBox-Vorlage).</summary>
public sealed record IntervalOption(int Months)
{
    public override string ToString() => Months == 0 ? "aus" : $"{Months} Monate";

}
