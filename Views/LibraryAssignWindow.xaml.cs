using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Dateien aus Manuals/Software, die beim Start nicht automatisch zugeordnet werden konnten.</summary>
public partial class LibraryAssignWindow : Window
{
    private const string NewSoftware = "+ Neue Software anlegen …";
    private List<DeviceChoice> _devices;
    private List<Software> _software;

    /// <summary>Ziel im Auswahlfeld: Gerät oder Software.</summary>
    private sealed class Target
    {
        public long? DeviceId { get; init; }
        public long? SoftwareId { get; init; }
        public string Name { get; init; } = "";
        public override string ToString() => Name;
    }

    public bool Changed { get; private set; }

    public LibraryAssignWindow()
    {
        InitializeComponent();
        Load();
    }

    private void Load()
    {
        _devices = App.Db.GetDevices().Where(d => !d.IsWishlist)
            .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => new DeviceChoice { Id = d.Id, Name = d.Name }).ToList();
        _devices.Insert(0, new DeviceChoice { Id = null, Name = "– Gerät wählen –" });
        _software = App.Db.GetSoftware();
        Render();
    }

    private void Render()
    {
        ListPanel.Children.Clear();
        var items = FileLibrary.Pending;
        if (items.Count == 0)
        {
            ListPanel.Children.Add(new TextBlock { Text = "Alle Dateien sind zugeordnet.", Style = (Style)FindResource("Muted"), FontSize = 14.5, Margin = new Thickness(0, 10, 0, 0) });
            return;
        }
        foreach (var grp in items.GroupBy(i => i.Kind).OrderBy(g => Array.IndexOf(FileLibrary.AllKinds, g.Key)))
        {
            ListPanel.Children.Add(new TextBlock { Text = $"{grp.Key}  ({grp.Count()})", Style = (Style)FindResource("H2"), FontSize = 17, Margin = new Thickness(0, 14, 0, 8) });
            var card = new Border { Style = (Style)FindResource("Card"), Padding = new Thickness(0, 4, 0, 4) };
            var sp = new StackPanel();
            card.Child = sp;
            bool first = true;
            foreach (var u in grp.OrderBy(x => x.RelativePath, StringComparer.CurrentCultureIgnoreCase))
            {
                if (!first) sp.Children.Add(new Border { Height = 1, Background = (Brush)FindResource("DividerBrush"), Margin = new Thickness(16, 0, 16, 0) });
                sp.Children.Add(Row(u));
                first = false;
            }
            ListPanel.Children.Add(card);
        }
    }

    private UIElement Row(FileLibrary.Unassigned u)
    {
        var g = new Grid { Margin = new Thickness(16, 10, 12, 10) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var name = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        var open = new Button { Style = (Style)FindResource("LinkButton"), Content = u.FileName, FontSize = 14.5, HorizontalAlignment = HorizontalAlignment.Left, Foreground = (Brush)FindResource("TextBrush"), ToolTip = "Datei öffnen" };
        open.Click += (_, _) => { if (File.Exists(u.Path)) Shell.Open(u.Path); };
        name.Children.Add(open);
        var dir = Path.GetDirectoryName(u.RelativePath);
        long size = 0; try { size = new FileInfo(u.Path).Length; } catch { }
        name.Children.Add(new TextBlock { Text = $"{dir}  ·  {Fmt.Size(size)}", Style = (Style)FindResource("Muted"), FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis });
        g.Children.Add(name);

        var box = new ComboBox { Height = 40, VerticalAlignment = VerticalAlignment.Center };
        if (u.Kind != FileLibrary.KindSoftware)
        {
            var list = new List<Target> { new() { Name = "– Gerät oder Software wählen –" } };
            list.AddRange(_devices.Where(d => d.Id.HasValue).Select(d => new Target { DeviceId = d.Id, Name = d.Name }));
            list.AddRange(_software.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).Select(x => new Target { SoftwareId = x.Id, Name = "Software: " + x.Name }));
            box.ItemsSource = list;
            box.SelectedIndex = 0;
        }
        else
        {
            var list = new List<object> { NewSoftware };
            list.AddRange(_software.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).Select(s => (object)new DeviceChoice { Id = s.Id, Name = s.Name }));
            box.ItemsSource = list;
            box.SelectedIndex = 0;
        }
        Grid.SetColumn(box, 1);
        g.Children.Add(box);

        var acts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        var assign = new Button { Style = (Style)FindResource("PrimaryButton"), Content = "Zuordnen" };
        assign.Click += (_, _) => Assign(u, box.SelectedItem);
        var ignore = new Button { Style = (Style)FindResource("SecondaryButton"), Content = "Ignorieren", Margin = new Thickness(8, 0, 0, 0), ToolTip = "Datei nicht mehr anzeigen (bleibt im Ordner)" };
        ignore.Click += (_, _) => { App.Db.IgnoreFile(u.Path); FileLibrary.Remove(u); Changed = true; Render(); };
        acts.Children.Add(assign);
        acts.Children.Add(ignore);
        Grid.SetColumn(acts, 2);
        g.Children.Add(acts);
        return g;
    }

    private void Assign(FileLibrary.Unassigned u, object target)
    {
        if (u.Kind != FileLibrary.KindSoftware)
        {
            if (target is Target { DeviceId: long devId }) App.Db.AddDocument(FileLibrary.Doc(devId, u.Path));
            else if (target is Target { SoftwareId: long sId })
                App.Db.AddSoftwareDocument(new SoftwareDocument { SoftwareId = sId, Title = u.FileName, Path = u.Path, DocType = FileStore.Describe(u.Path).DocType, AddedAt = DateTime.Now });
            else { MessageBox.Show("Bitte zuerst ein Gerät oder eine Software wählen.", "Zuordnen", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        }
        else if (target is string s && s == NewSoftware)
        {
            var (name, version) = FileLibrary.GuessSoftware(u.Path);
            var w = new SoftwareEditWindow(0, null, FileLibrary.IsInstaller(u.Path) ? u.Path : null, name, version) { Owner = this };
            if (w.ShowDialog() != true) return;
            if (!FileLibrary.IsInstaller(u.Path))
            {
                var sw = App.Db.GetSoftware().OrderByDescending(x => x.Id).FirstOrDefault();
                if (sw != null) App.Db.AddSoftwareDocument(new SoftwareDocument { SoftwareId = sw.Id, Title = u.FileName, Path = u.Path, DocType = "Dokument", AddedAt = DateTime.Now });
            }
            _software = App.Db.GetSoftware();
        }
        else if (target is DeviceChoice { Id: long swId })
        {
            var sw = App.Db.GetSoftware(swId);
            if (sw != null && string.IsNullOrWhiteSpace(sw.InstallerPath) && FileLibrary.IsInstaller(u.Path)) App.Db.SetInstallerPath(swId, u.Path);
            else App.Db.AddSoftwareDocument(new SoftwareDocument { SoftwareId = swId, Title = u.FileName, Path = u.Path, DocType = FileLibrary.IsInstaller(u.Path) ? "Installer" : "Dokument", AddedAt = DateTime.Now });
        }
        else return;
        FileLibrary.Remove(u);
        Changed = true;
        Render();
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e) => Shell.Open(FileLibrary.ProjectRoot);
    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = Changed;
}
