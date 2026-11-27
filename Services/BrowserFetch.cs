using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace FUStudioInventar.Services;

/// <summary>
/// Lädt eine Seite mit der Edge-Engine (WebView2) in einem unsichtbaren Fenster.
/// Fallback für Shops, die einfache Abrufe mit 403 ablehnen (Bot-Schutz, z. B. Music Store).
/// </summary>
public static class BrowserFetch
{
    private static string UserDataFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FUStudioInventar", "WebView2");

    /// <summary>Ist die WebView2-Laufzeit (in Windows 11 enthalten) installiert?</summary>
    public static bool Available
    {
        get
        {
            try { return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()); }
            catch { return false; }
        }
    }

    /// <summary>HTML der Seite nach dem Laden (inkl. eventueller Bot-Prüfung) oder null.</summary>
    public static Task<string> GetHtmlAsync(string url, CancellationToken ct)
    {
        var app = Application.Current;
        if (app == null) return Task.FromResult<string>(null);
        return app.Dispatcher.Invoke(() => RunAsync(url, ct));
    }

    private static async Task<string> RunAsync(string url, CancellationToken ct)
    {
        Window host = null;
        WebView2 view = null;
        try
        {
            view = new WebView2();
            host = new Window
            {
                Width = 1280, Height = 900,
                Left = -20000, Top = -20000,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                ShowActivated = false,
                Focusable = false,
                Content = view,
                Title = "FUStudioInventar-Abruf"
            };
            host.Show();

            Directory.CreateDirectory(UserDataFolder);
            var env = await CoreWebView2Environment.CreateAsync(null, UserDataFolder);
            await view.EnsureCoreWebView2Async(env);
            var core = view.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultScriptDialogsEnabled = false;
            // keine neuen Fenster/Pop-ups
            core.NewWindowRequested += (_, e) => e.Handled = true;

            var first = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            core.NavigationCompleted += (_, e) => first.TrySetResult(e.IsSuccess);
            core.Navigate(url);

            using (ct.Register(() => first.TrySetCanceled()))
                await first.Task;

            // Bot-Prüfungen leiten nach einigen Sekunden auf die echte Seite weiter:
            // warten, bis Produktdaten (JSON-LD oder og:title) im Dokument stehen.
            string html = null;
            for (int i = 0; i < 20 && !ct.IsCancellationRequested; i++)
            {
                html = await ReadHtml(core);
                if (html != null && LooksLikeProduct(html)) return html;
                await Task.Delay(750, ct);
            }
            return html;
        }
        catch (OperationCanceledException) { return null; }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("BrowserFetch: " + ex.Message);
            return null;
        }
        finally
        {
            try { view?.Dispose(); } catch { }
            try { host?.Close(); } catch { }
        }
    }

    private static async Task<string> ReadHtml(CoreWebView2 core)
    {
        try
        {
            var json = await core.ExecuteScriptAsync("document.documentElement.outerHTML");
            return string.IsNullOrEmpty(json) || json == "null" ? null : JsonSerializer.Deserialize<string>(json);
        }
        catch { return null; }
    }

    private static bool LooksLikeProduct(string html) =>
        html.Contains("application/ld+json", StringComparison.OrdinalIgnoreCase)
        || html.Contains("og:title", StringComparison.OrdinalIgnoreCase);
}
