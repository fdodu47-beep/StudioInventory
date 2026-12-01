using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Hinweis auf eine neue Version mit Änderungen und „Jetzt installieren“ (ab 1.32.0).</summary>
public sealed class UpdateWindow : Window
{
    private readonly UpdateService.Release _rel;
    private readonly ProgressBar _progress;
    private readonly TextBlock _status;
    private readonly Button _install, _later, _skip;
    private CancellationTokenSource _cts;

    /// <summary>Beim Start: im Hintergrund prüfen und nur bei einer neueren, nicht übersprungenen Version melden.</summary>
    public static async void CheckOnStartup(Window owner)
    {
        try
        {
            if (!AppSettings.UpdateCheck) return;
            await Task.Delay(TimeSpan.FromSeconds(8));
            var r = await UpdateService.CheckAsync();
            if (!r.IsNewer) return;
            if (AppSettings.SkippedVersion == r.Latest.Version.ToString()) return;
            if (owner == null || !owner.IsLoaded) return;
            new UpdateWindow(r.Latest) { Owner = owner }.ShowDialog();
        }
        catch { /* Update-Prüfung ist optional */ }
    }

    /// <summary>Manuell (Einstellungen): Ergebnis immer melden.</summary>
    public static async Task CheckNow(Window owner)
    {
        var r = await UpdateService.CheckAsync();
        if (r.Error != null)
        {
            Dlg.Show(owner, r.Error, "Updates", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (!r.IsNewer)
        {
            Toast.Show(Loc.F("Du hast die neueste Version ({0}).", UpdateService.CurrentText), null, Toast.Kind.Success, translate: false);
            return;
        }
        new UpdateWindow(r.Latest) { Owner = owner }.ShowDialog();
    }

    public UpdateWindow(UpdateService.Release rel)
    {
        _rel = rel;
        var app = Application.Current;
        Brush R(string key) => (Brush)app.FindResource(key);
        Style St(string key) => (Style)app.FindResource(key);

        Title = Loc.T("Update verfügbar");
        Width = 620;
        SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        Background = R("BgBrush");
        Foreground = R("TextBrush");
        FontFamily = (FontFamily)app.FindResource("UiFont");
        UseLayoutRounding = true;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 56, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0), UseAeroCaptionButtons = false });

        var root = new StackPanel();
        var head = new Grid { Height = 56, Background = R("SidebarBrush") };
        var ht = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(26, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        ht.Children.Add(new Border { Width = 4, Height = 24, CornerRadius = new CornerRadius(2), Background = R("AccentBarBrush"), Margin = new Thickness(0, 0, 16, 0) });
        ht.Children.Add(new TextBlock { Text = Loc.T("Update verfügbar"), FontSize = 20, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(ht);
        root.Children.Add(head);

        var body = new StackPanel { Margin = new Thickness(30, 20, 30, 16) };
        var line = new TextBlock
        {
            Text = Loc.F("Version {0} ist verfügbar – installiert ist {1}.", rel.Version, UpdateService.CurrentText),
            FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap
        };
        Loc.SetSkip(line, true);
        body.Children.Add(line);
        var how = new TextBlock
        {
            Text = UpdateService.IsInstalled
                ? Loc.T("Der Installer wird heruntergeladen und aktualisiert das Programm. Danach startet es neu; deine Daten bleiben unverändert.")
                : Loc.T("Die neue Programmdatei wird neben die alte geladen und nach dem Beenden ausgetauscht. Danach startet das Programm neu; deine Daten bleiben unverändert."),
            Style = St("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12)
        };
        body.Children.Add(how);
        body.Children.Add(new TextBlock { Text = Loc.T("Änderungen"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
        var notes = new TextBox
        {
            Text = CleanNotes(rel.Notes), IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Height = 260, FontSize = 13, Padding = new Thickness(10, 8, 10, 8)
        };
        Loc.SetSkip(notes, true);
        body.Children.Add(notes);
        _progress = new ProgressBar { Height = 8, Minimum = 0, Maximum = 1, Margin = new Thickness(0, 14, 0, 0), Visibility = Visibility.Collapsed };
        body.Children.Add(_progress);
        _status = new TextBlock { Style = St("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        Loc.SetSkip(_status, true);
        body.Children.Add(_status);
        root.Children.Add(body);

        var foot = new Border { Background = R("SidebarBrush"), BorderBrush = R("DividerBrush"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(30, 14, 30, 14) };
        var bar = new Grid();
        _skip = new Button { Style = St("LinkButton"), Content = Loc.T("Diese Version überspringen"), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        _skip.Click += (_, _) => { AppSettings.SkippedVersion = _rel.Version.ToString(); Close(); };
        bar.Children.Add(_skip);
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        _later = new Button { Style = St("SecondaryButton"), Content = Loc.T("Später"), IsCancel = true };
        _later.Click += (_, _) => { _cts?.Cancel(); Close(); };
        _install = new Button { Style = St("PrimaryButton"), Tag = "", Content = Loc.T("Jetzt installieren"), IsDefault = true, Margin = new Thickness(12, 0, 0, 0) };
        _install.Click += async (_, _) => await Install();
        right.Children.Add(_later);
        right.Children.Add(_install);
        bar.Children.Add(right);
        foot.Child = bar;
        root.Children.Add(foot);

        Content = new Border { BorderBrush = R("CardBorderHoverBrush"), BorderThickness = new Thickness(1), Child = root };
    }

    private static string CleanNotes(string md)
    {
        var lines = (md ?? "").Replace("\r\n", "\n").Split('\n')
            .Select(l => l.Replace("**", "").Replace("`", ""))
            .Select(l => l.StartsWith("- ") ? "•  " + l[2..] : l.StartsWith("  - ") ? "     –  " + l[4..] : l);
        var text = string.Join("\n", lines).Trim();
        return text.Length == 0 ? Loc.T("Keine Angaben.") : text;
    }

    private async Task Install()
    {
        _install.IsEnabled = _skip.IsEnabled = false;
        _progress.Visibility = Visibility.Visible;
        _status.Text = Loc.T("Lade herunter …");
        _cts = new CancellationTokenSource();
        try
        {
            var prog = new Progress<double>(p => { _progress.Value = p; _status.Text = Loc.F("Lade herunter … {0} %", (int)(p * 100)); });
            var err = await UpdateService.InstallAsync(_rel, prog, _cts.Token);
            if (err != null)
            {
                _status.Text = err;
                _install.IsEnabled = _skip.IsEnabled = true;
                return;
            }
            _status.Text = Loc.T("Update wird installiert – das Programm wird beendet und startet danach neu.");
            await Task.Delay(600);
            Application.Current.Shutdown();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _status.Text = Loc.F("Das Update ist fehlgeschlagen: {0}", ex.Message);
            _install.IsEnabled = _skip.IsEnabled = true;
        }
    }
}
