using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Einstellungen → Updates (ab 1.32.0): Prüfung beim Start, GitHub-Zugriffstoken, „Jetzt suchen“.</summary>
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

        UpdatePanel.Children.Add(new TextBlock { Text = Loc.T("GitHub-Zugriffstoken (nur nötig, solange das Repository privat ist)"), Style = (Style)FindResource("FieldLabel"), Margin = new Thickness(0, 0, 0, 6) });
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var box = new PasswordBox { Height = 40, VerticalContentAlignment = VerticalAlignment.Center };
        row.Children.Add(box);
        var save = new Button { Style = (Style)FindResource("SecondaryButton"), Content = Loc.T("Speichern"), Margin = new Thickness(12, 0, 0, 0) };
        Grid.SetColumn(save, 1);
        row.Children.Add(save);
        var remove = new Button { Style = (Style)FindResource("LinkButton"), Content = Loc.T("Entfernen"), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(remove, 2);
        row.Children.Add(remove);
        UpdatePanel.Children.Add(row);
        var state = new TextBlock { Style = (Style)FindResource("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        void ShowState() => state.Text = Loc.T(string.IsNullOrWhiteSpace(AppSettings.GitHubToken)
            ? "Kein Token gespeichert. Ein „fine-grained“ Token mit Lesezugriff auf „Contents“ für dieses Repository genügt."
            : "Token gespeichert (verschlüsselt, nur für diesen Windows-Benutzer auf diesem Rechner).");
        ShowState();
        save.Click += (_, _) =>
        {
            if (box.Password.Trim().Length == 0) return;
            AppSettings.GitHubToken = box.Password.Trim();
            box.Clear();
            ShowState();
            Toast.Show("Token gespeichert.");
        };
        remove.Click += (_, _) => { AppSettings.GitHubToken = ""; ShowState(); };
        UpdatePanel.Children.Add(state);

        var now = new Button { Style = (Style)FindResource("PrimaryButton"), Tag = "", Content = Loc.T("Jetzt nach Updates suchen"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 14, 0, 0) };
        now.Click += async (_, _) =>
        {
            now.IsEnabled = false;
            try { await UpdateWindow.CheckNow(Window.GetWindow(this)); }
            finally { now.IsEnabled = true; }
        };
        UpdatePanel.Children.Add(now);
    }
}
