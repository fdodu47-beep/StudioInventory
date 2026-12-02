using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Einstellungen → Wünsche per Telegram (ab 1.36.0): eigener Bot, Verbinden, Abholen.</summary>
public partial class SettingsView
{
    private void BuildTelegramPanel()
    {
        TelegramPanel.Children.Clear();
        Style S(string k) => (Style)FindResource(k);
        TextBlock Muted(string text, double top = 0)
        {
            var t = new TextBlock { Text = text, Style = S("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 8) };
            return t;
        }

        TelegramPanel.Children.Add(Muted(Loc.T("Unterwegs einen Shop-Link oder Gerätenamen an deinen eigenen Telegram-Bot schicken – z. B. „Moog Labyrinth bis 650 €“. Die App holt die Nachrichten beim Start und alle 15 Minuten ab; sie erscheinen auf der Wishlist unter „Wünsche vom Handy“.")));
        TelegramPanel.Children.Add(Muted(Loc.T("Einrichten: 1. In Telegram @BotFather öffnen, /newbot schicken, Namen vergeben und den Zugangsschlüssel (Token) kopieren. 2. Hier einfügen und speichern. 3. „Verbinden“ klicken und deinem Bot /start schicken."), 0));

        // Zugangsschlüssel (verschlüsselt, pro Rechner) – wird nie im Klartext angezeigt
        TelegramPanel.Children.Add(new TextBlock { Text = Loc.T("Zugangsschlüssel des Bots"), Style = S("FieldLabel"), Margin = new Thickness(0, 6, 0, 6) });
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var box = new PasswordBox { Width = 380, Height = 36, VerticalContentAlignment = VerticalAlignment.Center };
        var save = new Button { Style = S("SecondaryButton"), Content = Loc.T("Speichern und prüfen"), Margin = new Thickness(10, 0, 0, 0) };
        var remove = new Button { Style = S("LinkButton"), Content = Loc.T("Entfernen"), Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Visibility = TelegramInbox.HasToken ? Visibility.Visible : Visibility.Collapsed };
        row.Children.Add(box); row.Children.Add(save); row.Children.Add(remove);
        TelegramPanel.Children.Add(row);
        var keyInfo = new TextBlock { Style = S("Muted"), FontSize = 12.5, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap,
            Text = TelegramInbox.HasToken
                ? Loc.F("Gespeichert ({0}) – verschlüsselt nur auf diesem Rechner; auf dem zweiten Rechner noch einmal eintragen.", string.IsNullOrEmpty(TelegramInbox.BotName) ? "Bot" : TelegramInbox.BotName)
                : Loc.T("Noch kein Zugangsschlüssel gespeichert.") };
        Loc.SetSkip(keyInfo, true);
        TelegramPanel.Children.Add(keyInfo);

        var status = new TextBlock { FontSize = 14, Margin = new Thickness(0, 14, 0, 0), TextWrapping = TextWrapping.Wrap,
            Text = TelegramInbox.Connected ? Loc.F("Verbunden mit {0}.", TelegramInbox.ChatName.Length > 0 ? TelegramInbox.ChatName : Loc.T("deinem Telegram"))
                + (TelegramInbox.LastFetch.Length > 0 ? " " + Loc.F("Zuletzt abgeholt: {0}", TelegramInbox.LastFetch) : "")
                : Loc.T("Nicht verbunden.") };
        Loc.SetSkip(status, true);
        TelegramPanel.Children.Add(status);

        var auto = new CheckBox { Content = Loc.T("Beim Start und alle 15 Minuten abholen"), IsChecked = TelegramInbox.AutoFetch, Margin = new Thickness(0, 10, 0, 0) };
        auto.Click += (_, _) => TelegramInbox.AutoFetch = auto.IsChecked == true;
        TelegramPanel.Children.Add(auto);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        var connect = new Button { Style = S("SecondaryButton"), Tag = "", Content = Loc.T(TelegramInbox.Connected ? "Neu verbinden" : "Verbinden"), IsEnabled = TelegramInbox.HasToken };
        var fetch = new Button { Style = S("SecondaryButton"), Tag = "", Content = Loc.T("Jetzt abholen"), Margin = new Thickness(10, 0, 0, 0), IsEnabled = TelegramInbox.Connected };
        var disconnect = new Button { Style = S("LinkButton"), Content = Loc.T("Trennen"), Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Visibility = TelegramInbox.Connected ? Visibility.Visible : Visibility.Collapsed };
        buttons.Children.Add(connect); buttons.Children.Add(fetch); buttons.Children.Add(disconnect);
        TelegramPanel.Children.Add(buttons);
        TelegramPanel.Children.Add(Muted(Loc.T("Angenommen werden nur Nachrichten aus dem verbundenen Chat. Telegram hält ungelesene Nachrichten etwa 24 Stunden bereit – war die App länger aus, gehen ältere Nachrichten verloren."), 10));

        save.Click += async (_, _) =>
        {
            var token = box.Password.Trim();
            if (token.Length == 0) { Toast.Show("Bitte den Zugangsschlüssel aus @BotFather einfügen.", "Telegram", Toast.Kind.Warning); return; }
            var old = AppSettings.TelegramToken;
            AppSettings.TelegramToken = token;
            save.IsEnabled = false;
            try
            {
                var name = await TelegramInbox.TestAsync(CancellationToken.None);
                Toast.Show(Loc.F("Bot {0} gefunden.", name), "Telegram", Toast.Kind.Success, translate: false);
                BuildTelegramPanel();
            }
            catch (Exception ex)
            {
                AppSettings.TelegramToken = old;
                Toast.Show(Loc.T("Der Zugangsschlüssel wurde nicht angenommen:") + " " + ex.Message, "Telegram", Toast.Kind.Warning, translate: false);
            }
            finally { save.IsEnabled = true; box.Clear(); }
        };
        remove.Click += (_, _) =>
        {
            AppSettings.TelegramToken = "";
            BuildTelegramPanel();
        };
        connect.Click += async (_, _) =>
        {
            connect.IsEnabled = false;
            status.Text = Loc.F("Schick jetzt deinem Bot {0} in Telegram die Nachricht /start … (wartet bis zu 2 Minuten)",
                string.IsNullOrEmpty(TelegramInbox.BotName) ? "" : TelegramInbox.BotName);
            try
            {
                var ok = await TelegramInbox.ConnectAsync(CancellationToken.None);
                Toast.Show(ok ? Loc.T("Telegram verbunden.") : Loc.T("Keine /start-Nachricht angekommen – bitte noch einmal versuchen."), "Telegram",
                    ok ? Toast.Kind.Success : Toast.Kind.Warning, translate: false);
            }
            catch (Exception ex) { Toast.Show(ex.Message, "Telegram", Toast.Kind.Warning, translate: false); }
            BuildTelegramPanel();
        };
        fetch.Click += async (_, _) =>
        {
            fetch.IsEnabled = false;
            try
            {
                var n = await TelegramInbox.FetchAsync(CancellationToken.None);
                Toast.Show(Loc.N(n, "{0} neuer Wunsch vom Handy.", "{0} neue Wünsche vom Handy."), "Telegram", Toast.Kind.Success, translate: false);
            }
            catch (Exception ex) { Toast.Show(ex.Message, "Telegram", Toast.Kind.Warning, translate: false); }
            BuildTelegramPanel();
        };
        disconnect.Click += (_, _) => { TelegramInbox.Disconnect(); BuildTelegramPanel(); };
    }
}
