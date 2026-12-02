using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Wünsche vom Handy (ab 1.36.0): eingegangene Telegram-Nachrichten übernehmen oder verwerfen.</summary>
public class WishInboxWindow : Window
{
    private readonly StackPanel _list = new();
    private readonly TextBlock _summary;
    private readonly Button _fetch;

    private Brush R(string key) => (Brush)Application.Current.FindResource(key);
    private Style St(string key) => (Style)Application.Current.FindResource(key);

    public static void Open(Window owner)
    {
        new WishInboxWindow { Owner = owner }.ShowDialog();
        TelegramInboxChanged();
    }

    private static void TelegramInboxChanged() => PriceWatch.NotifyChanged();

    private WishInboxWindow()
    {
        var app = Application.Current;
        Title = Loc.T("Wünsche vom Handy");
        Background = R("BgBrush");
        Foreground = R("TextBrush");
        FontFamily = (FontFamily)app.FindResource("UiFont");
        UseLayoutRounding = true;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        MinWidth = 720; MinHeight = 420;
        var wa = SystemParameters.WorkArea;
        Width = Math.Min(980, wa.Width * 0.75);
        Height = Math.Min(720, wa.Height * 0.8);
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

        var head = new Grid { Height = 56, Background = R("SidebarBrush") };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ht = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        ht.Children.Add(new Border { Width = 4, Height = 24, CornerRadius = new CornerRadius(2), Background = R("AccentBarBrush"), Margin = new Thickness(0, 0, 16, 0) });
        ht.Children.Add(new TextBlock { Text = Loc.T("Wünsche vom Handy"), FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(ht);
        var close = new Button { Style = St("CloseCaptionButton"), Content = "", ToolTip = Loc.T("Schließen"), VerticalAlignment = VerticalAlignment.Top };
        close.Click += (_, _) => Close();
        Grid.SetColumn(close, 1);
        head.Children.Add(close);
        grid.Children.Add(head);

        var body = new Grid { Margin = new Thickness(30, 18, 30, 12) };
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _summary = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14, Margin = new Thickness(0, 0, 0, 12), Foreground = R("TextMutedBrush") };
        Loc.SetSkip(_summary, true);
        body.Children.Add(_summary);
        var card = new Border { Style = St("Card"), Padding = new Thickness(18, 8, 18, 8) };
        card.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _list };
        Grid.SetRow(card, 1);
        body.Children.Add(card);
        Grid.SetRow(body, 1);
        grid.Children.Add(body);

        var foot = new Border { Background = R("SidebarBrush"), BorderBrush = R("DividerBrush"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(30, 12, 30, 12) };
        var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        _fetch = new Button { Style = St("SecondaryButton"), Tag = "", Content = Loc.T("Jetzt abholen") };
        _fetch.Click += async (_, _) =>
        {
            _fetch.IsEnabled = false;
            try { await Task.Run(PhoneCopy.ImportInbox); }
            catch (Exception ex) { Toast.Show(ex.Message, "Android", Toast.Kind.Warning, translate: false); }
            try { if (TelegramInbox.HasToken && TelegramInbox.Connected) await TelegramInbox.FetchAsync(CancellationToken.None); }
            catch (Exception ex) { Toast.Show(ex.Message, "Telegram", Toast.Kind.Warning, translate: false); }
            finally { _fetch.IsEnabled = true; Render(); }
        };
        var ok = new Button { Style = St("PrimaryButton"), Content = Loc.T("Schließen"), Margin = new Thickness(12, 0, 0, 0), IsCancel = true };
        ok.Click += (_, _) => Close();
        btns.Children.Add(_fetch);
        btns.Children.Add(ok);
        foot.Child = btns;
        Grid.SetRow(foot, 2);
        grid.Children.Add(foot);

        Content = new Border { BorderBrush = R("CardBorderHoverBrush"), BorderThickness = new Thickness(1), Child = grid };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        Render();
    }

    private void Render()
    {
        _list.Children.Clear();
        var items = App.Db.GetWishInbox();
        _summary.Text = items.Count == 0
            ? Loc.T("Keine neuen Wünsche. Schick deinem Telegram-Bot einen Shop-Link oder einen Gerätenamen, z. B. „Moog Labyrinth bis 650 €“.")
            : Loc.N(items.Count, "{0} Wunsch vom Handy – übernehmen öffnet „Neuer Wunsch“ mit den Angaben aus der Nachricht.",
                "{0} Wünsche vom Handy – übernehmen öffnet „Neuer Wunsch“ mit den Angaben aus der Nachricht.");
        foreach (var it in items)
        {
            var row = new Border { BorderBrush = R("DividerBrush"), BorderThickness = new Thickness(0, _list.Children.Count == 0 ? 0 : 1, 0, 0), Padding = new Thickness(0, 10, 0, 10) };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var left = new StackPanel();
            var title = new TextBlock { Text = it.Name.Length > 0 ? it.Name : Shops.Host(it.Url) ?? it.Url, FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            Loc.SetSkip(title, true);
            left.Children.Add(title);
            var parts = new List<string>();
            parts.Add(it.Source == "android" ? Loc.T("Android-App") : "Telegram");
            if (it.Price.HasValue) parts.Add(Loc.F("Zielpreis {0}", Fmt.Price(it.Price)));
            if (it.Source == "android" && it.Text.Length > 0) parts.Add(it.Text);
            if (it.Url.Length > 0) parts.Add(it.Url);
            if (DateTime.TryParse(it.Received, CultureInfo.InvariantCulture, DateTimeStyles.None, out var when)) parts.Add(Fmt.DateAndTime(when));
            var sub = new TextBlock { Text = string.Join("  ·  ", parts), Foreground = R("TextMutedBrush"), FontSize = 12.5, Margin = new Thickness(0, 3, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            Loc.SetSkip(sub, true);
            left.Children.Add(sub);
            g.Children.Add(left);

            var bs = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
            var take = new Button { Style = St("PrimaryButton"), Tag = "", Content = Loc.T("Übernehmen") };
            var item = it;
            take.Click += (_, _) =>
            {
                var w = new EditDeviceWindow(null, Catalog.StatusWishlist, thomannUrl: item.Url.Length > 0 ? item.Url : null,
                    presetName: item.Name.Length > 0 ? item.Name : "", presetPrice: item.Price) { Owner = this };
                if (w.ShowDialog() != true) return;
                App.Db.CloseWishInbox(item.Id);
                Render();
            };
            var drop = new Button { Style = St("SecondaryButton"), Content = Loc.T("Verwerfen"), Margin = new Thickness(10, 0, 0, 0) };
            drop.Click += (_, _) => { App.Db.CloseWishInbox(item.Id); Render(); };
            bs.Children.Add(take);
            bs.Children.Add(drop);
            Grid.SetColumn(bs, 1);
            g.Children.Add(bs);
            row.Child = g;
            _list.Children.Add(row);
        }
    }
}
