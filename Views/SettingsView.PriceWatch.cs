using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Helpers;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Einstellungen → Preisalarm (ab 1.35.0): Quellen, automatische Prüfung, Zubehör-Grenze.</summary>
public partial class SettingsView
{
    private void BuildPricePanel()
    {
        PricePanel.Children.Clear();
        Style S(string k) => (Style)FindResource(k);
        PricePanel.Children.Add(new TextBlock
        {
            Text = Loc.T("Prüft für jeden Wunsch die Shop-Links am Wunsch, sucht in deinen Favoriten-Shops und liest die Angebote bei kleinanzeigen.de (deutschlandweit). Alarm gibt es bei einem Preis bei oder unter dem Zielpreis, bei einem gesunkenen Preis und bei neuen Kleinanzeigen."),
            Style = S("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12)
        });

        CheckBox Check(string text, bool value, Action<bool> set)
        {
            var cb = new CheckBox { Content = Loc.T(text), IsChecked = value, Margin = new Thickness(0, 0, 0, 8) };
            cb.Click += (_, _) => set(cb.IsChecked == true);
            PricePanel.Children.Add(cb);
            return cb;
        }
        Check("Beim Start automatisch prüfen (höchstens einmal täglich)", PriceWatch.AutoCheck, v => PriceWatch.AutoCheck = v);
        Check("Kleinanzeigen einbeziehen", PriceWatch.UseKleinanzeigen, v => PriceWatch.UseKleinanzeigen = v);
        Check("In den Favoriten-Shops suchen", PriceWatch.SearchShops, v => PriceWatch.SearchShops = v);

        var searchable = Shops.Favorites.Where(s => !string.IsNullOrWhiteSpace(s.SearchUrl) && s.SearchUrl.Contains("{q}")).Select(s => s.Name).ToList();
        var other = Shops.Favorites.Where(s => !searchable.Contains(s.Name)).Select(s => s.Name).ToList();
        var shopInfo = new TextBlock
        {
            Text = (searchable.Count > 0 ? Loc.F("Durchsucht werden: {0}.", string.Join(", ", searchable)) : Loc.T("Kein Favoriten-Shop hat eine Such-Adresse."))
                   + (other.Count > 0 ? " " + Loc.F("Ohne Such-Adresse (nur über Links am Wunsch): {0} – Such-Adresse unter „Shops“ eintragen.", string.Join(", ", other)) : ""),
            Style = S("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(26, -2, 0, 10)
        };
        Loc.SetSkip(shopInfo, true);
        PricePanel.Children.Add(shopInfo);

        var minRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        minRow.Children.Add(new TextBlock { Text = Loc.T("Kleinanzeigen unter"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        var min = new TextBox { Text = PriceWatch.MinPercent.ToString(), Width = 56, Height = 32, VerticalContentAlignment = VerticalAlignment.Center, HorizontalContentAlignment = HorizontalAlignment.Right };
        Loc.SetSkip(min, true);
        min.LostFocus += (_, _) => { if (int.TryParse(min.Text.Trim(), out var v)) PriceWatch.MinPercent = v; min.Text = PriceWatch.MinPercent.ToString(); };
        minRow.Children.Add(min);
        minRow.Children.Add(new TextBlock { Text = Loc.T("% des Zielpreises ausblenden (Zubehör, Lockangebote)"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
        PricePanel.Children.Add(minRow);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        var now = new Button { Style = S("SecondaryButton"), Tag = "", Content = Loc.T("Preise jetzt prüfen") };
        var log = new Button { Style = S("LinkButton"), Content = Loc.T("Protokoll öffnen"), Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            ToolTip = Loc.T("Abrufe der Shops und von Kleinanzeigen (online.log im Datenordner)") };
        buttons.Children.Add(now);
        buttons.Children.Add(log);
        PricePanel.Children.Add(buttons);

        var last = new TextBlock { Style = S("Muted"), FontSize = 12.5, Margin = new Thickness(0, 8, 0, 0) };
        Loc.SetSkip(last, true);
        void ShowLast() => last.Text = string.IsNullOrEmpty(PriceWatch.LastRun) ? Loc.T("Noch nicht geprüft.") : Loc.F("Zuletzt geprüft: {0}", PriceWatch.LastRun);
        ShowLast();
        PricePanel.Children.Add(last);

        now.Click += async (_, _) =>
        {
            if (PriceWatch.Running) return;
            now.IsEnabled = false;
            var progress = new Progress<string>(name => last.Text = Loc.F("Prüfe „{0}“ …", name));
            try
            {
                var r = await PriceWatch.CheckAllAsync(progress, CancellationToken.None);
                Toast.Show(Loc.N(r.Wishes, "{0} Wunsch geprüft", "{0} Wünsche geprüft") + ", " + Loc.N(r.NewAlarms, "{0} neues Angebot", "{0} neue Angebote") + "." +
                           (r.Problems.Count > 0 ? "\n" + string.Join("\n", r.Problems.Take(3)) : ""), Loc.T("Preisalarm"),
                    r.Problems.Count > 0 ? Toast.Kind.Warning : Toast.Kind.Success, translate: false);
            }
            catch (Exception ex) { Dlg.Show(Window.GetWindow(this), "Die Preise konnten nicht geprüft werden:" + "\n\n" + ex.Message, "Preisalarm", MessageBoxButton.OK, MessageBoxImage.Warning); }
            finally { now.IsEnabled = true; ShowLast(); }
        };
        log.Click += (_, _) => { if (File.Exists(OnlineLog.FilePath)) Shell.Open(OnlineLog.FilePath); else Toast.Show("Noch kein Protokoll vorhanden."); };
    }
}
