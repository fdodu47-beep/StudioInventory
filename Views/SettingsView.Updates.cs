using System.Windows;
using System.Windows.Controls;
using StudioInventory.Services;

namespace StudioInventory.Views;

/// <summary>Einstellungen → Updates (ab 1.32.0): Prüfung beim Start und „Jetzt suchen“ (öffentliches Repository, kein Token nötig).</summary>
public partial class SettingsView
{
    private void BuildUpdatePanel()
    {
        UpdatePanel.Children.Clear();
        var info = new TextBlock
        {
            Text = Loc.F("Installiert: Version {0}  ·  {1}", UpdateService.CurrentText,
                UpdateService.IsInstalled ? Loc.T(UpdateService.IsAllUsers ? "per Installer für alle Benutzer" : "per Installer für diesen Benutzer") : Loc.T("einzelne Programmdatei ohne Installation")),
            Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
        };
        Loc.SetSkip(info, true);
        UpdatePanel.Children.Add(info);

        var check = new CheckBox { Content = Loc.T("Beim Start nach Updates suchen (auf diesem Rechner)"), IsChecked = AppSettings.UpdateCheck, Margin = new Thickness(0, 0, 0, 12) };
        check.Click += (_, _) => AppSettings.UpdateCheck = check.IsChecked == true;
        UpdatePanel.Children.Add(check);

        var now = new Button { Style = (Style)FindResource("PrimaryButton"), Tag = "", Content = Loc.T("Jetzt nach Updates suchen"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 0) };
        now.Click += async (_, _) =>
        {
            now.IsEnabled = false;
            try { await UpdateWindow.CheckNow(Window.GetWindow(this)); }
            finally { now.IsEnabled = true; }
        };
        UpdatePanel.Children.Add(now);
    }
}
