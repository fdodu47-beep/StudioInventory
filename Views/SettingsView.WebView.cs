using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Helpers;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Einstellungen → WebView (ab 1.34.0): Handy-Ansicht im Ordner „WebView“, Auswahl der angezeigten Angaben.</summary>
public partial class SettingsView
{
    private void BuildWebViewPanel()
    {
        WebViewPanel.Children.Clear();
        var intro = new TextBlock
        {
            Text = Loc.T("Nur lesende Webseite des Inventars fürs Handy („Hab ich das schon?“). Die App schreibt sie in den Ausgabeordner (Standard: „WebView“ im Projektordner); die Einbindung in den Webserver (z. B. Web Station der Synology) übernimmst du selbst."),
            Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        WebViewPanel.Children.Add(intro);

        WebViewPanel.Children.Add(new TextBlock { Text = Loc.T("Ausgabeordner"), Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 0, 0, 4) });
        var pathRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        var path = new TextBlock { Text = WebViewExporter.Folder, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        Loc.SetSkip(path, true);
        pathRow.Children.Add(path);
        var change = new Button { Style = (Style)FindResource("LinkButton"), Content = Loc.T("Ordner ändern …"), VerticalAlignment = VerticalAlignment.Center };
        change.Click += (_, _) =>
        {
            var dlg = new Microsoft.Win32.OpenFolderDialog { Title = Loc.T("Ausgabeordner für die WebView wählen") };
            try { if (Directory.Exists(WebViewExporter.Folder)) dlg.InitialDirectory = WebViewExporter.Folder; } catch { }
            if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;
            WebViewExporter.SetFolder(dlg.FolderName);
            BuildWebViewPanel();
            Toast.Show(Loc.F("Ausgabeordner: {0}", WebViewExporter.Folder), "WebView", Toast.Kind.Success, translate: false);
        };
        pathRow.Children.Add(change);
        if (WebViewExporter.IsCustomFolder)
        {
            var reset = new Button { Style = (Style)FindResource("LinkButton"), Content = Loc.T("Standard wiederherstellen"), Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            reset.Click += (_, _) => { WebViewExporter.SetFolder(null); BuildWebViewPanel(); };
            pathRow.Children.Add(reset);
        }
        WebViewPanel.Children.Add(pathRow);

        var auto = new CheckBox { Content = Loc.T("Beim Beenden der App automatisch aktualisieren"), IsChecked = WebViewExporter.AutoExport, Margin = new Thickness(0, 0, 0, 12) };
        auto.Click += (_, _) => WebViewExporter.AutoExport = auto.IsChecked == true;
        WebViewPanel.Children.Add(auto);

        WebViewPanel.Children.Add(new TextBlock { Text = Loc.T("Titel der Seite"), Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 0, 0, 6) });
        var title = new TextBox { Text = WebViewExporter.Title, Height = 36, VerticalContentAlignment = VerticalAlignment.Center, MaxWidth = 420, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 300 };
        Loc.SetSkip(title, true);
        title.LostFocus += (_, _) => WebViewExporter.Title = title.Text;
        WebViewPanel.Children.Add(title);

        WebViewPanel.Children.Add(new TextBlock { Text = Loc.T("Bereiche"), Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 16, 0, 6) });
        WebViewPanel.Children.Add(new TextBlock { Text = Loc.T("„Geräte“ ist immer dabei, mit Name, Hersteller, Kategorie und Status."), Style = (Style)FindResource("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        WebViewPanel.Children.Add(Checks(WebViewExporter.Sections));

        WebViewPanel.Children.Add(new TextBlock { Text = Loc.T("Angaben zu den Geräten"), Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 16, 0, 6) });
        WebViewPanel.Children.Add(Checks(WebViewExporter.Fields));

        WebViewPanel.Children.Add(new TextBlock
        {
            Text = Loc.T("Lizenzschlüssel, Konto-E-Mails, Zugangsdaten und Dateien (Rechnungen, Handbücher) werden nie exportiert. Vorsicht bei Preisen und Seriennummern, wenn die Seite aus dem Internet erreichbar ist."),
            Style = (Style)FindResource("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0)
        });

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        var now = new Button { Style = (Style)FindResource("PrimaryButton"), Tag = "", Content = Loc.T("Jetzt aktualisieren") };
        var open = new Button { Style = (Style)FindResource("SecondaryButton"), Content = Loc.T("Im Browser öffnen"), Margin = new Thickness(10, 0, 0, 0) };
        var folder = new Button { Style = (Style)FindResource("LinkButton"), Content = Loc.T("Ordner öffnen"), Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        buttons.Children.Add(now);
        buttons.Children.Add(open);
        buttons.Children.Add(folder);
        WebViewPanel.Children.Add(buttons);

        var last = new TextBlock { Style = (Style)FindResource("Muted"), FontSize = 12.5, Margin = new Thickness(0, 8, 0, 0) };
        Loc.SetSkip(last, true);
        void ShowLast() => last.Text = string.IsNullOrEmpty(WebViewExporter.LastExport)
            ? Loc.T("Noch nicht erstellt.")
            : Loc.F("Zuletzt aktualisiert: {0}", WebViewExporter.LastExport);
        ShowLast();
        WebViewPanel.Children.Add(last);

        async Task<bool> Run()
        {
            WebViewExporter.Title = title.Text;
            now.IsEnabled = false;
            try
            {
                var n = await Task.Run(WebViewExporter.Export);
                ShowLast();
                Toast.Show(Loc.N(n, "WebView aktualisiert ({0} Eintrag).", "WebView aktualisiert ({0} Einträge)."), "WebView", Toast.Kind.Success, translate: false);
                return true;
            }
            catch (Exception ex)
            {
                Dlg.Show(Window.GetWindow(this), "Die WebView konnte nicht geschrieben werden:" + "\n\n" + ex.Message, "WebView", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            finally { now.IsEnabled = true; }
        }

        now.Click += async (_, _) => await Run();
        open.Click += async (_, _) =>
        {
            if (!File.Exists(WebViewExporter.IndexFile) && !await Run()) return;
            Shell.Open(WebViewExporter.IndexFile);
        };
        folder.Click += (_, _) =>
        {
            try { Directory.CreateDirectory(WebViewExporter.Folder); } catch { }
            Shell.Open(WebViewExporter.Folder);
        };
    }

    private static WrapPanel Checks((string Key, string Label, bool Default)[] items)
    {
        var wrap = new WrapPanel();
        foreach (var (key, label, _) in items)
        {
            var cb = new CheckBox { Content = Loc.T(label), IsChecked = WebViewExporter.IsOn(key), Margin = new Thickness(0, 0, 22, 8), MinWidth = 250 };
            var k = key;
            cb.Click += (_, _) => WebViewExporter.SetOn(k, cb.IsChecked == true);
            wrap.Children.Add(cb);
        }
        return wrap;
    }
}
