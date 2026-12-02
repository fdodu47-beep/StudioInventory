using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Helpers;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Einstellungen → Android-App (ab 1.38.0): optionale Handy-Kopie in Google Drive.</summary>
public partial class SettingsView
{
    private void BuildPhonePanel()
    {
        PhonePanel.Children.Clear();
        Style S(string k) => (Style)FindResource(k);

        PhonePanel.Children.Add(new TextBlock
        {
            Text = Loc.T("Deine Daten bleiben lokal. Auf Wunsch legt die App beim Beenden eine Kopie für die Android-App in einen Ordner von „Google Drive für Windows“ – mit denselben Bereichen und Angaben wie die WebView, ohne Lizenzschlüssel, Zugangsdaten und Dateien. Neue Wünsche aus der Android-App erscheinen unter „Wünsche vom Handy“."),
            Style = S("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
        });

        var on = new CheckBox { Content = Loc.T("Handy-Kopie auf diesem Rechner erstellen"), IsChecked = PhoneCopy.Enabled, Margin = new Thickness(0, 0, 0, 12) };
        PhonePanel.Children.Add(on);

        PhonePanel.Children.Add(new TextBlock { Text = Loc.T("Ordner in Google Drive"), Style = S("FieldLabel"), Margin = new Thickness(0, 0, 0, 4) });
        var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
        var path = new TextBlock
        {
            Text = PhoneCopy.Folder.Length > 0 ? PhoneCopy.Folder : Loc.T("Noch kein Ordner gewählt – z. B. ein Ordner „FUStudioInventar-Handy“ in „Meine Ablage“ von Google Drive."),
            FontSize = 12.5, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0)
        };
        Loc.SetSkip(path, PhoneCopy.Folder.Length > 0);
        row.Children.Add(path);
        var choose = new Button { Style = S("LinkButton"), Content = Loc.T("Ordner wählen …"), VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(choose);
        PhonePanel.Children.Add(row);

        on.Click += (_, _) =>
        {
            if (on.IsChecked == true && PhoneCopy.Folder.Length == 0 && !ChooseFolder()) { on.IsChecked = false; return; }
            PhoneCopy.Enabled = on.IsChecked == true;
            BuildPhonePanel();
        };
        choose.Click += (_, _) => { if (ChooseFolder()) BuildPhonePanel(); };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var now = new Button { Style = S("SecondaryButton"), Tag = "\uE72C", Content = Loc.T("Jetzt aktualisieren"), IsEnabled = PhoneCopy.Enabled };
        var folder = new Button { Style = S("LinkButton"), Content = Loc.T("Ordner öffnen"), Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, IsEnabled = PhoneCopy.Folder.Length > 0 };
        buttons.Children.Add(now);
        buttons.Children.Add(folder);
        PhonePanel.Children.Add(buttons);

        var last = new TextBlock { Style = S("Muted"), FontSize = 12.5, Margin = new Thickness(0, 8, 0, 0) };
        Loc.SetSkip(last, true);
        void ShowLast() => last.Text = string.IsNullOrEmpty(PhoneCopy.LastExport) ? Loc.T("Noch nicht erstellt.") : Loc.F("Zuletzt aktualisiert: {0}", PhoneCopy.LastExport);
        ShowLast();
        PhonePanel.Children.Add(last);

        PhonePanel.Children.Add(new TextBlock
        {
            Text = Loc.T("Die Bereiche und Angaben stellst du unter „WebView (Handy-Ansicht)“ ein. Google Drive für Windows muss laufen; der Modus „Streamen“ oder „Spiegeln“ ist egal, die Kopie ist klein."),
            Style = S("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0)
        });

        now.Click += async (_, _) =>
        {
            now.IsEnabled = false;
            try
            {
                var n = await Task.Run(PhoneCopy.Export);
                ShowLast();
                Toast.Show(Loc.N(n, "Handy-Kopie aktualisiert ({0} Eintrag).", "Handy-Kopie aktualisiert ({0} Einträge)."), "Android", Toast.Kind.Success, translate: false);
            }
            catch (Exception ex)
            {
                Dlg.Show(Window.GetWindow(this), "Die Handy-Kopie konnte nicht geschrieben werden:" + "\n\n" + ex.Message, "Android", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally { now.IsEnabled = true; }
        };
        folder.Click += (_, _) =>
        {
            try { Directory.CreateDirectory(PhoneCopy.Folder); } catch { }
            Shell.Open(PhoneCopy.Folder);
        };
    }

    private bool ChooseFolder()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = Loc.T("Ordner für die Handy-Kopie wählen (in Google Drive)") };
        try { if (Directory.Exists(PhoneCopy.Folder)) dlg.InitialDirectory = PhoneCopy.Folder; } catch { }
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return false;
        PhoneCopy.Folder = dlg.FolderName;
        return true;
    }
}
