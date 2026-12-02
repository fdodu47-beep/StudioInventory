using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Preisalarm (ab 1.35.0): Angebote zu einem Wunsch (Shops und Kleinanzeigen) oder alle neuen Alarme.
/// Mit eigenem Suchbegriff, Ausschlusswörtern, „Jetzt prüfen“, Ausblenden einzelner Anzeigen und Preisverlauf der Shops.
/// Beim Schließen gelten die angezeigten Alarme als gesehen.
/// </summary>
public class PriceOffersWindow : Window
{
    private readonly Device _device; // null = alle Alarme
    private readonly StackPanel _list = new();
    private readonly TextBlock _summary;
    private readonly CheckBox _showHidden;
    private readonly Button _check;
    private TextBox _query, _exclude;
    private CheckBox _enabled;
    private PriceWatchSettings _settings;
    private CancellationTokenSource _cts;

    private Brush R(string key) => (Brush)Application.Current.FindResource(key);
    private Style St(string key) => (Style)Application.Current.FindResource(key);

    public static void ShowFor(Window owner, Device d)
    {
        var w = new PriceOffersWindow(d) { Owner = owner };
        w.ShowDialog();
    }

    private PriceOffersWindow(Device d)
    {
        _device = d;
        var app = Application.Current;
        var title = d == null ? Loc.T("Preisalarm – neue Angebote") : Loc.F("Angebote: {0}", d.Name);
        Title = title;
        Background = R("BgBrush");
        Foreground = R("TextBrush");
        FontFamily = (FontFamily)app.FindResource("UiFont");
        UseLayoutRounding = true;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        MinWidth = 760; MinHeight = 480;
        var wa = SystemParameters.WorkArea;
        Width = Math.Min(1080, wa.Width * 0.8);
        Height = Math.Min(860, wa.Height * 0.88);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        try { Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/app.ico")); } catch { }
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 56, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false
        });

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Kopf
        var head = new Grid { Height = 56, Background = R("SidebarBrush") };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ht = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        ht.Children.Add(new Border { Width = 4, Height = 24, CornerRadius = new CornerRadius(2), Background = R("AccentBarBrush"), Margin = new Thickness(0, 0, 16, 0) });
        var htText = new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        Loc.SetSkip(htText, true);
        ht.Children.Add(htText);
        head.Children.Add(ht);
        var close = new Button { Style = St("CloseCaptionButton"), Content = "", ToolTip = Loc.T("Schließen"), VerticalAlignment = VerticalAlignment.Top };
        close.Click += (_, _) => Close();
        Grid.SetColumn(close, 1);
        head.Children.Add(close);
        grid.Children.Add(head);

        // Inhalt
        var body = new Grid { Margin = new Thickness(30, 18, 30, 12) };
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _summary = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 0, 0, 12), Foreground = R("TextMutedBrush") };
        Loc.SetSkip(_summary, true);
        body.Children.Add(_summary);
        if (d != null)
        {
            var opts = BuildOptions(d);
            Grid.SetRow(opts, 1);
            body.Children.Add(opts);
        }
        var card = new Border { Style = St("Card"), Padding = new Thickness(18, 8, 18, 8) };
        card.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _list };
        Grid.SetRow(card, 2);
        body.Children.Add(card);
        Grid.SetRow(body, 1);
        grid.Children.Add(body);

        // Fuß
        var foot = new Border { Background = R("SidebarBrush"), BorderBrush = R("DividerBrush"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(30, 12, 30, 12) };
        var fg = new Grid();
        fg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _showHidden = new CheckBox { Content = Loc.T("Ausgeblendete Anzeigen zeigen"), VerticalAlignment = VerticalAlignment.Center, Visibility = d == null ? Visibility.Collapsed : Visibility.Visible };
        _showHidden.Click += (_, _) => Render();
        fg.Children.Add(_showHidden);
        var btns = new StackPanel { Orientation = Orientation.Horizontal };
        if (d != null)
        {
            var ka = new Button { Style = St("SecondaryButton"), Tag = "", Content = Loc.T("Bei Kleinanzeigen öffnen") };
            ka.Click += (_, _) => Shell.Open(PriceWatch.KleinanzeigenUrl(PriceWatch.QueryFor(_device, _settings)));
            btns.Children.Add(ka);
        }
        _check = new Button { Style = St("SecondaryButton"), Tag = "", Content = Loc.T(d == null ? "Alle Preise prüfen" : "Jetzt prüfen"), Margin = new Thickness(12, 0, 0, 0) };
        _check.Click += async (_, _) => await CheckNow();
        btns.Children.Add(_check);
        var ok = new Button { Style = St("PrimaryButton"), Content = Loc.T("Schließen"), Margin = new Thickness(12, 0, 0, 0), IsCancel = true };
        ok.Click += (_, _) => Close();
        btns.Children.Add(ok);
        Grid.SetColumn(btns, 1);
        fg.Children.Add(btns);
        foot.Child = fg;
        Grid.SetRow(foot, 2);
        grid.Children.Add(foot);

        Content = new Border { BorderBrush = R("CardBorderHoverBrush"), BorderThickness = new Thickness(1), Child = grid };
        StateChanged += (_, _) => ((Border)Content).Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Closing += (_, _) =>
        {
            _cts?.Cancel();
            SaveOptions();
            App.Db.ClearAlarms(_device?.Id);
        };
        Closed += (_, _) => PriceWatch.NotifyChanged();
        Render();
    }

    private FrameworkElement BuildOptions(Device d)
    {
        _settings = App.Db.GetPriceWatch(d.Id);
        var panel = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        panel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var q = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
        q.Children.Add(new TextBlock { Text = Loc.T("Suchbegriff"), Style = St("FieldLabel"), Margin = new Thickness(0, 0, 0, 4) });
        _query = new TextBox { Text = _settings.Query, Height = 34, VerticalContentAlignment = VerticalAlignment.Center, ToolTip = Loc.F("Leer = „{0}“", PriceWatch.QueryFor(d, null)) };
        Loc.SetSkip(_query, true);
        q.Children.Add(_query);
        panel.Children.Add(q);

        var x = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
        x.Children.Add(new TextBlock { Text = Loc.T("Ausschließen (Wörter, durch Komma getrennt)"), Style = St("FieldLabel"), Margin = new Thickness(0, 0, 0, 4) });
        _exclude = new TextBox { Text = _settings.Exclude, Height = 34, VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = Loc.T("Immer ausgeschlossen: ") + string.Join(", ", PriceWatch.DefaultExclude) };
        Loc.SetSkip(_exclude, true);
        x.Children.Add(_exclude);
        Grid.SetColumn(x, 1);
        panel.Children.Add(x);

        _enabled = new CheckBox { Content = Loc.T("Preisalarm für diesen Wunsch"), IsChecked = _settings.Enabled, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 8) };
        Grid.SetColumn(_enabled, 2);
        panel.Children.Add(_enabled);
        return panel;
    }

    private void SaveOptions()
    {
        if (_device == null || _settings == null) return;
        _settings.Query = _query.Text.Trim();
        _settings.Exclude = _exclude.Text.Trim();
        _settings.Enabled = _enabled.IsChecked == true;
        App.Db.SavePriceWatch(_settings);
    }

    private async Task CheckNow()
    {
        SaveOptions();
        _check.IsEnabled = false;
        _cts = new CancellationTokenSource();
        var progress = new Progress<string>(name => _summary.Text = Loc.F("Prüfe „{0}“ …", name));
        try
        {
            var r = _device == null
                ? await PriceWatch.CheckAllAsync(progress, _cts.Token)
                : await PriceWatch.CheckOneAsync(_device, progress, _cts.Token);
            Render();
            if (r.Problems.Count > 0)
                Toast.Show(string.Join("\n", r.Problems.Take(4)), Loc.T("Preisalarm"), Toast.Kind.Warning, translate: false);
        }
        catch (OperationCanceledException) { }
        finally { _check.IsEnabled = true; }
    }

    private void Render()
    {
        _list.Children.Clear();
        var wishes = App.Db.GetDevices().Where(x => x.IsWishlist).ToDictionary(x => x.Id);
        var offers = App.Db.GetOffers(_device?.Id)
            .Where(o => wishes.ContainsKey(o.DeviceId))
            .Where(o => _device == null ? o.HasAlarm : (_showHidden.IsChecked == true || !o.Hidden))
            .ToList();

        if (_device != null)
        {
            var target = _device.Price is > 0 ? Fmt.Price(_device.Price) : Loc.T("kein Zielpreis");
            var last = App.Db.GetPriceWatch(_device.Id).LastCheck;
            _summary.Text = Loc.F("Zielpreis: {0}", target) + "  ·  " +
                            (string.IsNullOrEmpty(last) ? Loc.T("Noch nicht geprüft.") : Loc.F("Zuletzt geprüft: {0}", ShortDate(last)));
        }
        else
            _summary.Text = offers.Count == 0 ? Loc.T("Keine neuen Angebote.") : Loc.N(offers.Count, "{0} neues Angebot", "{0} neue Angebote");

        if (offers.Count == 0)
        {
            _list.Children.Add(new TextBlock { Text = Loc.T(_device == null ? "Keine neuen Angebote." : "Noch keine Angebote gefunden. „Jetzt prüfen“ sucht in den Shops und bei Kleinanzeigen."),
                Foreground = R("TextMutedBrush"), Margin = new Thickness(0, 14, 0, 14), TextWrapping = TextWrapping.Wrap });
            return;
        }

        if (_device == null)
        {
            foreach (var g in offers.GroupBy(o => o.DeviceId).OrderBy(g => wishes[g.Key].Name))
            {
                var dv = wishes[g.Key];
                _list.Children.Add(Header(dv.Name + (dv.Price is > 0 ? "  ·  " + Loc.F("Zielpreis: {0}", Fmt.Price(dv.Price)) : "")));
                foreach (var o in g.OrderBy(o => o.Price)) _list.Children.Add(Row(o, dv));
            }
            return;
        }

        var shops = offers.Where(o => !o.IsKleinanzeigen).OrderBy(o => o.Price).ToList();
        var kas = offers.Where(o => o.IsKleinanzeigen).OrderBy(o => o.Price).ToList();
        _list.Children.Add(Header(Loc.T("Shops")));
        if (shops.Count == 0) _list.Children.Add(Muted(Loc.T("Kein Shop-Preis gefunden. Hinterlege am Wunsch einen Shop-Link oder trage unter Einstellungen → Shops eine Such-Adresse ein.")));
        foreach (var o in shops) _list.Children.Add(Row(o, _device));
        var hist = HistoryText(_device.Id);
        if (!string.IsNullOrEmpty(hist)) _list.Children.Add(Muted(hist));

        _list.Children.Add(Header(Loc.F("Kleinanzeigen ({0})", kas.Count)));
        if (kas.Count == 0) _list.Children.Add(Muted(Loc.T("Keine passenden Anzeigen.")));
        foreach (var o in kas) _list.Children.Add(Row(o, _device));
    }

    private TextBlock Header(string text)
    {
        var t = new TextBlock { Text = text, FontSize = 15.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 14, 0, 6) };
        Loc.SetSkip(t, true);
        return t;
    }

    private TextBlock Muted(string text)
    {
        var t = new TextBlock { Text = text, Foreground = R("TextMutedBrush"), FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        Loc.SetSkip(t, true);
        return t;
    }

    private FrameworkElement Row(PriceOffer o, Device d)
    {
        var row = new Border { BorderBrush = R("DividerBrush"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 9, 0, 9), Opacity = o.Hidden || !o.Active ? 0.55 : 1 };
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel();
        var top = new StackPanel { Orientation = Orientation.Horizontal };
        if (o.HasAlarm)
        {
            var badge = new Border
            {
                Background = R(o.Alarm == PriceOffer.AlarmTarget ? "OkPillBgBrush" : "PillBgBrush"),
                BorderBrush = R(o.Alarm == PriceOffer.AlarmTarget ? "OkPillBorderBrush" : "PillBorderBrush"),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(0, 0, 10, 0),
                Child = new TextBlock { Text = PriceWatch.AlarmLabel(o.Alarm), FontSize = 12, Foreground = R(o.Alarm == PriceOffer.AlarmTarget ? "OkPillTextBrush" : "PillTextBrush") }
            };
            top.Children.Add(badge);
        }
        var title = new TextBlock { Text = o.Title, FontSize = 14.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 620 };
        Loc.SetSkip(title, true);
        top.Children.Add(title);
        left.Children.Add(top);
        var parts = new List<string> { o.IsKleinanzeigen ? "Kleinanzeigen" : o.Shop };
        if (!string.IsNullOrWhiteSpace(o.Location)) parts.Add(o.Location);
        if (!string.IsNullOrWhiteSpace(o.Posted)) parts.Add(o.Posted);
        if (o.Shipping) parts.Add(Loc.T("Versand möglich"));
        if (!o.Active) parts.Add(Loc.T("nicht mehr gefunden"));
        if (o.Hidden) parts.Add(Loc.T("ausgeblendet"));
        var sub = new TextBlock { Text = string.Join("  ·  ", parts), Foreground = R("TextMutedBrush"), FontSize = 12.5, Margin = new Thickness(0, 3, 0, 0) };
        Loc.SetSkip(sub, true);
        left.Children.Add(sub);
        g.Children.Add(left);

        var price = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 18, 0), HorizontalAlignment = HorizontalAlignment.Right };
        var pt = new TextBlock
        {
            Text = o.IsKleinanzeigen && !string.IsNullOrWhiteSpace(o.PriceText) ? o.PriceText : Fmt.Price(o.Price),
            FontSize = 15, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right,
            Foreground = d.Price is > 0 && o.Price <= d.Price ? R("SuccessBrush") : R("TextBrush")
        };
        Loc.SetSkip(pt, true);
        price.Children.Add(pt);
        if (o.PrevPrice is > 0 && o.Price.HasValue && Math.Abs(o.PrevPrice.Value - o.Price.Value) > 0.009)
        {
            var prev = new TextBlock
            {
                Text = (o.Price < o.PrevPrice ? "▼ " : "▲ ") + Loc.F("vorher {0}", Fmt.Price(o.PrevPrice)), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right,
                Foreground = o.Price < o.PrevPrice ? R("SuccessBrush") : R("TextMutedBrush")
            };
            Loc.SetSkip(prev, true);
            price.Children.Add(prev);
        }
        Grid.SetColumn(price, 1);
        g.Children.Add(price);

        var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var open = new Button { Style = St("SecondaryButton"), Tag = "", Content = Loc.T("Öffnen") };
        open.Click += (_, _) => Shell.Open(o.Url);
        btns.Children.Add(open);
        if (o.IsKleinanzeigen && _device != null)
        {
            var hide = new Button { Style = St("LinkButton"), Content = Loc.T(o.Hidden ? "Einblenden" : "Ausblenden"), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            hide.Click += (_, _) => { App.Db.SetOfferHidden(o.Id, !o.Hidden); Render(); };
            btns.Children.Add(hide);
        }
        Grid.SetColumn(btns, 2);
        g.Children.Add(btns);
        row.Child = g;
        return row;
    }

    /// <summary>Preisverlauf der Shops: niedrigster und höchster Preis seit Beginn der Beobachtung.</summary>
    private static string HistoryText(long deviceId)
    {
        var h = App.Db.GetPriceHistory(deviceId);
        if (h.Count < 2) return "";
        var parts = h.GroupBy(x => x.Shop).Select(g =>
        {
            var min = g.Min(x => x.Price);
            var max = g.Max(x => x.Price);
            var since = ShortDate(g.First().Day);
            return Math.Abs(max - min) < 0.01
                ? Loc.F("{0}: unverändert seit {1}", g.Key, since)
                : Loc.F("{0}: {1} bis {2} seit {3}", g.Key, Fmt.Price(min), Fmt.Price(max), since);
        });
        return Loc.T("Preisverlauf") + ": " + string.Join("  ·  ", parts);
    }

    private static string ShortDate(string iso) =>
        DateTime.TryParse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt)
            ? (iso.Length > 10 ? Fmt.DateAndTime(dt) : Fmt.Date(dt)) : iso;
}
