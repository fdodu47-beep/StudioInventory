using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Seite „Dateien“ mit vier Reitern: Dokumente · Firmware · Software &amp; Treiber · Sounds &amp; Presets.</summary>
public partial class DocumentsView : UserControl
{
    private enum Tab { Docs, Firmware, Software, Sounds }

    /// <summary>Zuletzt gewählter Reiter (bleibt beim Zurückkehren erhalten).</summary>
    private static Tab _lastTab = Tab.Docs;

    private Tab _tab;
    private List<DeviceDocument> _docs = new();
    private List<FirmwareEntry> _fw = new();
    private List<Software> _sw = new();
    private List<SoundItem> _sounds = new();
    private bool _ready;

    public DocumentsView(string tab = null)
    {
        InitializeComponent();
        LoadData();
        _tab = tab switch
        {
            FileOrganizer.AreaFirmware => Tab.Firmware,
            FileOrganizer.AreaSoftware => Tab.Software,
            FileOrganizer.AreaSounds => Tab.Sounds,
            FileOrganizer.AreaDocuments => Tab.Docs,
            _ => _lastTab
        };
        _ready = true;
        (_tab switch { Tab.Firmware => TabFirmware, Tab.Software => TabSoftware, Tab.Sounds => TabSounds, _ => TabDocs }).IsChecked = true;
        Render();
    }

    private void LoadData()
    {
        _docs = App.Db.GetAllDocuments();
        _fw = App.Db.GetAllFirmware();
        _sw = App.Db.GetSoftware();
        _sounds = App.Db.GetSounds();
        TabDocs.Content = Loc.F("Dokumente ({0})", _docs.Count);
        TabFirmware.Content = Loc.F("Firmware ({0})", _fw.Count);
        TabSoftware.Content = Loc.F("Software & Treiber ({0})", _sw.Count);
        TabSounds.Content = Loc.F("Sounds & Presets ({0})", _sounds.Count);
    }

    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        _tab = sender == TabFirmware ? Tab.Firmware : sender == TabSoftware ? Tab.Software : sender == TabSounds ? Tab.Sounds : Tab.Docs;
        _lastTab = _tab;
        Render();
    }

    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        if (_ready) Render();
    }

    private void Reload()
    {
        LoadData();
        Render();
    }

    private bool Match(params string[] values)
    {
        var q = (SearchBox.Text ?? "").Trim();
        return q.Length == 0 || values.Any(v => (v ?? "").Contains(q, StringComparison.OrdinalIgnoreCase));
    }

    private T Res<T>(string key) => (T)FindResource(key);

    private void Render()
    {
        ListPanel.Children.Clear();
        ListInfo.Text = "";
        ListInfo.Foreground = Res<Brush>("WarningBrush");
        switch (_tab)
        {
            case Tab.Firmware: RenderFirmware(); break;
            case Tab.Software: RenderSoftware(); break;
            case Tab.Sounds: RenderSounds(); break;
            default: RenderDocs(); break;
        }
    }

    private void SetHeader(string glyph, string title, int count, string empty)
    {
        ListIcon.Text = glyph;
        ListTitle.Text = Loc.F(title + " ({0})", count);
        ListEmpty.Text = empty;
        ListEmpty.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // ------------------------------------------------------------ Dokumente

    /// <summary>Liste des aktuellen Reiters (mit Suche) als PDF.</summary>
    private void Pdf_Click(object sender, RoutedEventArgs e)
    {
        string title;
        string[] heads;
        double[] widths;
        List<string[]> rows;
        switch (_tab)
        {
            case Tab.Firmware:
                title = "Firmware";
                heads = new[] { "Gerät", "Komponente", "Version", "Stand", "Dateien" };
                widths = new[] { 2.2, 1.3, 1.4, 1.3, 2.0 };
                rows = _fw.Where(f => Match(f.DeviceName, f.Component, f.Version, f.DisplayState) || f.Files.Any(x => Match(x.Title, x.Role)))
                    .OrderBy(f => f.DeviceName, StringComparer.CurrentCultureIgnoreCase)
                    .Select(f => new[] { f.DeviceName, f.Component, f.VersionText, f.DisplayState, string.Join(", ", f.Files.Select(x => x.Title)) }).ToList();
                break;
            case Tab.Software:
                title = "Software & Treiber";
                heads = new[] { "Software", "Typ", "Version", "Installer", "Geräte" };
                widths = new[] { 2.0, 1.2, 0.8, 2.4, 1.6 };
                rows = _sw.Where(s => Match(s.Name, s.Manufacturer, s.Type, s.DeviceName, s.Version))
                    .OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Select(s => new[] { s.Name, s.Type, s.Version, string.Join(", ", s.Installers.Select(i => i.FileName)), string.Join(", ", s.DeviceNames) }).ToList();
                break;
            case Tab.Sounds:
                title = "Sounds & Presets";
                heads = new[] { "Datei", "Art", "Gerät / Software", "Notiz" };
                widths = new[] { 2.4, 1.0, 1.8, 2.2 };
                rows = _sounds.Where(s => Match(s.Title, s.Kind, s.Notes, s.OwnerName))
                    .Select(s => new[] { s.Title, s.Kind, s.OwnerName, s.Notes }).ToList();
                break;
            default:
                title = "Dokumente";
                heads = new[] { "Dokument", "Art", "Gerät", "Größe", "Hinzugefügt" };
                widths = new[] { 2.6, 1.2, 1.8, 0.8, 1.0 };
                rows = _docs.Where(d => Match(d.Title, d.DeviceName, d.DocType, d.Language))
                    .Select(d => new[] { d.Title, d.Meta, d.DeviceName, d.SizeText, d.DateText }).ToList();
                break;
        }
        if (rows.Count == 0) { Toast.Show("Keine Einträge in der Liste."); return; }
        PdfExporter.ExportTables(title, Loc.N(rows.Count, "{0} Eintrag", "{0} Einträge"), new[] { ("", heads, widths, (IEnumerable<string[]>)rows) });
    }

    private void RenderDocs()
    {
        var list = _docs.Where(d => Match(d.Title, d.DeviceName, d.DocType, d.Language)).ToList();
        SetHeader("", "Dokumente", list.Count,
            "Keine Dokumente. Handbücher und Belege fügst du in der Detailansicht eines Geräts hinzu oder legst sie in den Ordner Manuals.");
        foreach (var d in list)
            ListPanel.Children.Add(FileRow(d.Extension, d.Title, d.Meta, d.Path, d.DeviceName, () => Open(d.DeviceId), d.SizeText, d.DateText,
                new (string, Action)[]
                {
                    ("Öffnen", () => OpenFile(d.Path)),
                    ("Im Explorer anzeigen", () => Shell.ShowInExplorer(d.Path)),
                    ("Entfernen", () => { if (Confirm(d.Title)) { App.Db.RemoveDocument(d); Reload(); } })
                }));
    }

    // ------------------------------------------------------------ Firmware

    private void RenderFirmware()
    {
        var list = _fw.Where(f => Match(f.DeviceName, f.Component, f.Version, f.DisplayState) || f.Files.Any(x => Match(x.Title, x.Role)))
            .OrderBy(f => f.DisplayState == "Update verfügbar" ? 0 : 1).ThenBy(f => f.DeviceName, StringComparer.CurrentCultureIgnoreCase).ToList();
        SetHeader("", "Firmware", list.Count,
            "Keine Firmware-Einträge. Firmware-Stände trägst du in den Gerätedetails unter „Firmware“ mit dem Stift ein; Update-Dateien legst du in den Ordner Firmware.");
        int updates = _fw.Count(f => f.DisplayState == "Update verfügbar");
        ListInfo.Text = updates > 0 ? Loc.N(updates, "{0} Update verfügbar", "{0} Updates verfügbar") : "";

        foreach (var f in list)
        {
            ListPanel.Children.Add(Divider());
            var g = new Grid { Height = 54, Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand, ToolTip = Loc.T("Gerät öffnen") };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(new TextBlock { Style = Res<Style>("Icon"), Text = f.Glyph, FontSize = 17, Foreground = Res<Brush>("TextMutedBrush"), Margin = new Thickness(4, 0, 0, 0) });
            var name = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            name.Children.Add(new TextBlock { Text = f.DeviceName, FontSize = 14.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            var sub = string.IsNullOrEmpty(f.FilesText) ? f.Component : $"{f.Component}  ·  {f.FilesText}";
            name.Children.Add(new TextBlock { Text = sub, Style = Res<Style>("Muted"), FontSize = 12.5, Margin = new Thickness(0, 2, 0, 0) });
            Grid.SetColumn(name, 1); g.Children.Add(name);
            var ver = new TextBlock { Text = f.VersionText, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 14, 0) };
            Grid.SetColumn(ver, 2); g.Children.Add(ver);
            var pill = StatePill(f);
            Grid.SetColumn(pill, 3); g.Children.Add(pill);
            var devId = f.DeviceId;
            g.MouseLeftButtonUp += (_, _) => Open(devId);
            ListPanel.Children.Add(g);

            foreach (var file in f.Files)
                ListPanel.Children.Add(SubFileRow(file));
        }
    }

    private UIElement StatePill(FirmwareEntry f)
    {
        var pill = new Border
        {
            CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 3, 10, 3), BorderThickness = new Thickness(1),
            BorderBrush = f.StateBrush, Background = Res<Brush>("OkPillBgBrush"), VerticalAlignment = VerticalAlignment.Center
        };
        pill.Child = new TextBlock { Text = f.DisplayState, FontSize = 12.5, Foreground = f.StateBrush };
        return pill;
    }

    private UIElement SubFileRow(FirmwareFile file)
    {
        var g = new Grid { Height = 40, Margin = new Thickness(40, 0, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var open = new Button { Style = Res<Style>("RowButton"), Padding = new Thickness(2, 0, 2, 0), ToolTip = Loc.T("Öffnen") };
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(Badge(file.Extension, 26, 30));
        sp.Children.Add(new TextBlock { Text = file.Title, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0), TextTrimming = TextTrimming.CharacterEllipsis });
        sp.Children.Add(new TextBlock { Text = file.Meta, Style = Res<Style>("Muted"), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center });
        open.Content = sp;
        open.Click += (_, _) => OpenFile(file.Path);
        g.Children.Add(open);
        var menu = MenuButton(new (string, Action)[]
        {
            ("Öffnen", () => OpenFile(file.Path)),
            ("Im Explorer anzeigen", () => Shell.ShowInExplorer(file.Path)),
            ("Als Update-Datei markieren", () => { App.Db.SetFirmwareFileRole(file.Id, FirmwareFile.RoleUpdate); Reload(); }),
            ("Als Changelog markieren", () => { App.Db.SetFirmwareFileRole(file.Id, FirmwareFile.RoleChangelog); Reload(); }),
            ("Als Anleitung markieren", () => { App.Db.SetFirmwareFileRole(file.Id, FirmwareFile.RoleGuide); Reload(); }),
            ("Als Update-Tool markieren", () => { App.Db.SetFirmwareFileRole(file.Id, FirmwareFile.RoleTool); Reload(); }),
            ("Entfernen", () => { if (Confirm(file.Title)) { App.Db.RemoveFirmwareFile(file.Id); Reload(); } })
        });
        Grid.SetColumn(menu, 1);
        g.Children.Add(menu);
        return g;
    }

    // ------------------------------------------------------------ Software & Treiber

    private void RenderSoftware()
    {
        var list = _sw.Where(s => Match(s.Name, s.Manufacturer, s.Type, s.DeviceName, s.Version))
            .OrderBy(s => s.IsDriver ? 0 : 1).ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        SetHeader("", "Software & Treiber", list.Count,
            "Keine Software. Software trägst du auf der Seite Software ein; Treiber legst du in den Ordner Treiber.");
        int drivers = _sw.Count(s => s.IsDriver);
        ListInfo.Text = drivers > 0 ? Loc.F("davon {0} Treiber", drivers) : "";
        ListInfo.Foreground = Res<Brush>("TextMutedBrush");

        foreach (var s in list)
        {
            var installers = s.Installers.OrderBy(i => InstallerPlatforms.Order(i.Platform)).ToList();
            var file = string.IsNullOrWhiteSpace(s.InstallerPath) ? "" : System.IO.Path.GetFileName(s.InstallerPath);
            var ext = string.IsNullOrEmpty(file) ? "–" : (System.IO.Path.GetExtension(file).TrimStart('.').ToUpperInvariant() is { Length: > 0 } e ? e : "EXE");
            var files = installers.Count switch
            {
                0 => "",
                1 => installers[0].FileName,
                _ => string.Join("  ·  ", installers.Select(i => (i.Platform.Length > 0 ? i.Platform : Loc.T("Alle Plattformen")) + ": " + i.FileName))
            };
            var meta = string.Join("  ·  ", new[] { s.Type, string.IsNullOrWhiteSpace(s.Version) ? "" : "v" + s.Version.TrimStart('v', 'V'), files }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var actions = new List<(string, Action)> { ("Bearbeiten", () => EditSoftware(s.Id)) };
            foreach (var i in installers)
            {
                var path = i.Path;
                var multi = installers.Count > 1 && i.Platform.Length > 0;
                actions.Add((multi ? $"Installer ({i.Platform}) starten / öffnen" : "Installer starten / öffnen", () => OpenFile(path)));
                actions.Add((multi ? $"Installer ({i.Platform}) im Explorer anzeigen" : "Im Explorer anzeigen", () => Shell.ShowInExplorer(path)));
            }
            var ownerName = s.DeviceNames.Count switch { 0 => "", 1 => s.DeviceNames[0], _ => Loc.F("{0} Geräte", s.DeviceNames.Count) };
            var firstDev = s.DeviceId ?? 0;
            var row = FileRow(ext, s.Name, meta, null, ownerName, firstDev > 0 ? () => Open(firstDev) : null, s.InstalledText, "", actions.ToArray(),
                onClick: () => EditSoftware(s.Id), ownerTip: s.DeviceName);
            ListPanel.Children.Add(row);
        }
    }

    private void EditSoftware(long id)
    {
        var w = new SoftwareEditWindow(id) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true) Reload();
    }

    // ------------------------------------------------------------ Sounds & Presets

    private void RenderSounds()
    {
        var list = _sounds.Where(s => Match(s.Title, s.Kind, s.Notes, s.OwnerName)).ToList();
        SetHeader("", "Sounds & Presets", list.Count,
            "Keine Sounds oder Presets. Lege SysEx-Dateien, Presets und Sample-Packs in die Ordner Presets bzw. Samples – sie werden beim Start zugeordnet.");
        foreach (var s in list)
        {
            Action owner = s.DeviceId is long d ? () => Open(d) : s.SoftwareId is long sid ? () => EditSoftware(sid) : null;
            ListPanel.Children.Add(FileRow(s.Extension, s.Title, s.Meta, s.Path, s.OwnerName, owner, s.SizeText, s.DateText,
                new (string, Action)[]
                {
                    ("Öffnen", () => OpenFile(s.Path)),
                    ("Im Explorer anzeigen", () => Shell.ShowInExplorer(s.Path)),
                    ("Notiz bearbeiten …", () => EditNote(s)),
                    ("Entfernen", () => { if (Confirm(s.Title)) { App.Db.RemoveSound(s.Id); Reload(); } })
                }));
        }
    }

    private void EditNote(SoundItem s)
    {
        var note = TextPrompt.Ask(Window.GetWindow(this), "Notiz", Loc.F("Notiz zu „{0}“ (z. B. „Bass für Song X“):", s.Title), s.Notes);
        if (note == null) return;
        App.Db.UpdateSoundNotes(s.Id, note.Trim());
        Reload();
    }

    // ------------------------------------------------------------ Bausteine

    private Border Divider() => new() { Height = 1, Background = Res<Brush>("DividerBrush") };

    private Border Badge(string ext, double w = 32, double h = 38)
    {
        var b = new Border
        {
            Width = w, Height = h, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1),
            Background = Res<Brush>("FileBadgeBgBrush"), BorderBrush = Res<Brush>("FileBadgeBorderBrush"), HorizontalAlignment = HorizontalAlignment.Left
        };
        b.Child = new TextBlock
        {
            Text = ext.Length > 4 ? ext[..4] : ext, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Res<Brush>("FileBadgeTextBrush"),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 4)
        };
        return b;
    }

    private UIElement FileRow(string ext, string title, string meta, string path, string owner, Action openOwner, string right1, string right2,
        (string Label, Action Act)[] actions, Action onClick = null, string ownerTip = null)
    {
        var sp = new StackPanel();
        sp.Children.Add(Divider());
        var g = new Grid { Height = 56 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });

        var main = new Button { Style = Res<Style>("RowButton"), Padding = new Thickness(2, 0, 2, 0), ToolTip = Loc.T(onClick != null ? "Bearbeiten" : "Öffnen") };
        var mg = new Grid();
        mg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
        mg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        mg.Children.Add(Badge(ext));
        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock { Text = title, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis });
        texts.Children.Add(new TextBlock { Text = meta, Style = Res<Style>("Muted"), FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis });
        Grid.SetColumn(texts, 1); mg.Children.Add(texts);
        main.Content = mg;
        main.Click += (_, _) => { if (onClick != null) onClick(); else if (path != null) OpenFile(path); };
        g.Children.Add(main);

        if (!string.IsNullOrEmpty(owner))
        {
            var ob = new Button { Style = Res<Style>("LinkButton"), Content = owner, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(10, 0, 10, 0), ToolTip = ownerTip };
            if (openOwner != null) ob.Click += (_, _) => openOwner();
            Grid.SetColumn(ob, 1); g.Children.Add(ob);
        }

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 8, 0) };
        right.Children.Add(new TextBlock { Text = right1 ?? "", FontSize = 13, HorizontalAlignment = HorizontalAlignment.Right });
        if (!string.IsNullOrEmpty(right2))
            right.Children.Add(new TextBlock { Text = right2, Style = Res<Style>("Muted"), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) });
        Grid.SetColumn(right, 2); g.Children.Add(right);

        var menu = MenuButton(actions);
        Grid.SetColumn(menu, 3); g.Children.Add(menu);
        sp.Children.Add(g);
        return sp;
    }

    private Button MenuButton((string Label, Action Act)[] actions)
    {
        var b = new Button { Style = Res<Style>("IconButton"), Content = "", ToolTip = Loc.T("Weitere Aktionen"), VerticalAlignment = VerticalAlignment.Center };
        var cm = new ContextMenu();
        foreach (var (label, act) in actions)
        {
            var mi = new MenuItem { Header = Loc.T(label) };
            mi.Click += (_, _) => act();
            cm.Items.Add(mi);
        }
        b.ContextMenu = cm;
        b.Click += (_, _) =>
        {
            cm.PlacementTarget = b;
            cm.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            cm.IsOpen = true;
        };
        return b;
    }

    private static void Open(long deviceId)
    {
        if (deviceId > 0) MainWindow.Instance.OpenDevice(deviceId);
    }

    private static void OpenFile(string path)
    {
        if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path))
        {
            Dlg.Show("Die Datei wurde nicht gefunden:\n" + path, "Datei", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Shell.Open(path);
    }

    private static bool Confirm(string title) =>
        Dlg.Show(Loc.F("„{0}“ aus der Liste entfernen? Die Datei selbst bleibt im Ordner.", title), "Entfernen",
            MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var folder = _tab switch
        {
            Tab.Firmware => FileLibrary.FolderFor(FileLibrary.KindFirmware),
            Tab.Software => FileLibrary.FolderFor(FileLibrary.KindSoftware),
            Tab.Sounds => FileLibrary.FolderFor(FileLibrary.KindPresets),
            _ => FileLibrary.FolderFor(FileLibrary.KindManuals)
        };
        System.IO.Directory.CreateDirectory(folder);
        Shell.Open(folder);
    }
}
