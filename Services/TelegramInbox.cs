using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using FUStudioInventar.Models;
using FUStudioInventar.Views;

namespace FUStudioInventar.Services;

/// <summary>
/// Wünsche vom Handy per Telegram (ab 1.36.0).
/// Ein eigener Bot (über @BotFather angelegt) nimmt Links und Texte an; die App holt sie beim Start und danach alle
/// 15 Minuten ab (getUpdates – kein eigener Server nötig) und legt sie in den Eingang. Angenommen werden nur Nachrichten
/// aus dem verbundenen Chat. Telegram hält ungelesene Nachrichten etwa 24 Stunden bereit.
/// </summary>
public static class TelegramInbox
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(30) };
    private const string Api = "https://api.telegram.org/bot";

    public static event Action Changed;
    public static bool Busy { get; private set; }

    // ------------------------------------------------------------ Einstellungen

    public static bool HasToken => !string.IsNullOrWhiteSpace(AppSettings.TelegramToken);

    /// <summary>Verbundener Chat (für alle Rechner gleich).</summary>
    public static long ChatId => long.TryParse(App.Db.GetMeta("tg_chat"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
    public static string ChatName => App.Db.GetMeta("tg_chat_name") ?? "";
    public static string BotName => App.Db.GetMeta("tg_bot") ?? "";
    public static bool Connected => ChatId != 0;
    public static string LastFetch => App.Db.GetMeta("tg_last") ?? "";

    public static bool AutoFetch
    {
        get => App.Db.GetMeta("tg_auto") != "0";
        set => App.Db.SetMeta("tg_auto", value ? "1" : "0");
    }

    private static long Offset
    {
        get => long.TryParse(App.Db.GetMeta("tg_offset"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
        set => App.Db.SetMeta("tg_offset", value.ToString(CultureInfo.InvariantCulture));
    }

    public static void Disconnect()
    {
        App.Db.SetMeta("tg_chat", "");
        App.Db.SetMeta("tg_chat_name", "");
    }

    // ------------------------------------------------------------ Telegram-Aufrufe

    private static async Task<JsonElement?> CallAsync(string method, Dictionary<string, string> args, CancellationToken ct)
    {
        var token = AppSettings.TelegramToken;
        if (string.IsNullOrWhiteSpace(token)) return null;
        using var content = new FormUrlEncodedContent(args ?? new Dictionary<string, string>());
        using var resp = await Client.PostAsync(Api + token.Trim() + "/" + method, content, ct);
        var json = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!root.TryGetProperty("ok", out var ok) || !ok.GetBoolean())
        {
            var desc = root.TryGetProperty("description", out var d) ? d.GetString() : ((int)resp.StatusCode).ToString(CultureInfo.InvariantCulture);
            throw new InvalidOperationException("Telegram: " + desc);
        }
        return root.GetProperty("result").Clone();
    }

    /// <summary>Zugangsschlüssel prüfen; gibt den Namen des Bots zurück (@name).</summary>
    public static async Task<string> TestAsync(CancellationToken ct)
    {
        var r = await CallAsync("getMe", null, ct);
        var name = r?.TryGetProperty("username", out var u) == true ? "@" + u.GetString() : "";
        App.Db.SetMeta("tg_bot", name);
        return name;
    }

    private static Task SendAsync(long chat, string text, CancellationToken ct) =>
        CallAsync("sendMessage", new Dictionary<string, string>
        {
            ["chat_id"] = chat.ToString(CultureInfo.InvariantCulture), ["text"] = text, ["disable_web_page_preview"] = "true"
        }, ct);

    private static async Task<List<JsonElement>> UpdatesAsync(CancellationToken ct)
    {
        var r = await CallAsync("getUpdates", new Dictionary<string, string>
        {
            ["offset"] = Offset.ToString(CultureInfo.InvariantCulture), ["timeout"] = "0", ["allowed_updates"] = "[\"message\"]"
        }, ct);
        var list = new List<JsonElement>();
        if (r is { ValueKind: JsonValueKind.Array } arr)
            foreach (var u in arr.EnumerateArray()) list.Add(u);
        return list;
    }

    private static void Ack(JsonElement update)
    {
        if (update.TryGetProperty("update_id", out var id)) Offset = Math.Max(Offset, id.GetInt64() + 1);
    }

    private static (long Chat, string Name, string Text) Read(JsonElement update)
    {
        if (!update.TryGetProperty("message", out var m)) return (0, "", "");
        long chat = m.TryGetProperty("chat", out var c) && c.TryGetProperty("id", out var ci) ? ci.GetInt64() : 0;
        string name = "";
        if (m.TryGetProperty("from", out var f))
        {
            name = f.TryGetProperty("first_name", out var fn) ? fn.GetString() ?? "" : "";
            if (f.TryGetProperty("username", out var un)) name += (name.Length > 0 ? " " : "") + "(@" + un.GetString() + ")";
        }
        var text = m.TryGetProperty("text", out var t) ? t.GetString() : m.TryGetProperty("caption", out var cap) ? cap.GetString() : "";
        return (chat, name, text ?? "");
    }

    // ------------------------------------------------------------ Verbinden

    /// <summary>Auf „/start“ an den Bot warten (bis zu 2 Minuten) und diesen Chat als einzigen zulassen.</summary>
    public static async Task<bool> ConnectAsync(CancellationToken ct)
    {
        var until = DateTime.Now.AddMinutes(2);
        while (DateTime.Now < until && !ct.IsCancellationRequested)
        {
            foreach (var u in await UpdatesAsync(ct))
            {
                Ack(u);
                var (chat, name, text) = Read(u);
                if (chat == 0 || !text.TrimStart().StartsWith("/start", StringComparison.OrdinalIgnoreCase)) continue;
                App.Db.SetMeta("tg_chat", chat.ToString(CultureInfo.InvariantCulture));
                App.Db.SetMeta("tg_chat_name", name);
                await SendAsync(chat, Loc.T("Verbunden mit FU Studio Inventar. Schick mir einen Shop-Link oder einen Gerätenamen – z. B. „Moog Labyrinth bis 650 €“ – und er landet im Eingang der Wishlist."), ct);
                Notify();
                return true;
            }
            await Task.Delay(2000, ct);
        }
        return false;
    }

    // ------------------------------------------------------------ Abholen

    /// <summary>Neue Nachrichten abholen. Gibt die Zahl neuer Einträge im Eingang zurück.</summary>
    public static async Task<int> FetchAsync(CancellationToken ct)
    {
        if (!HasToken || !Connected || Busy) return 0;
        Busy = true;
        int added = 0;
        try
        {
            var allowed = ChatId;
            foreach (var u in await UpdatesAsync(ct))
            {
                var (chat, _, text) = Read(u);
                Ack(u);
                if (chat != allowed || string.IsNullOrWhiteSpace(text)) continue;
                var t = text.Trim();
                if (t.StartsWith("/start", StringComparison.OrdinalIgnoreCase)) continue;
                if (t.StartsWith("/hilfe", StringComparison.OrdinalIgnoreCase) || t.StartsWith("/help", StringComparison.OrdinalIgnoreCase))
                {
                    await SendAsync(chat, Loc.T("Schick einen Shop-Link (z. B. von Thomann) oder einen Gerätenamen, gern mit Zielpreis: „Moog Labyrinth bis 650 €“. Die App holt die Nachrichten beim Start und alle 15 Minuten ab."), ct);
                    continue;
                }
                var item = Parse(t);
                App.Db.AddWishInbox(item);
                added++;
                var what = item.Name.Length > 0 ? item.Name : item.Url;
                await SendAsync(chat, "📥 " + Loc.F("Im Eingang der Wishlist: {0}", what) + (item.Price.HasValue ? " · " + Loc.F("Zielpreis {0}", Fmt.Price(item.Price)) : ""), ct);
            }
            App.Db.SetMeta("tg_last", Fmt.DateAndTime(DateTime.Now));
        }
        finally
        {
            Busy = false;
            Notify();
        }
        return added;
    }

    private static void Notify() => Application.Current?.Dispatcher.BeginInvoke(new Action(() => Changed?.Invoke()));

    /// <summary>Beim Start und danach alle 15 Minuten abholen (solange die App läuft).</summary>
    public static async void StartPolling()
    {
        await Task.Delay(TimeSpan.FromSeconds(15));
        while (true)
        {
            try
            {
                if (AutoFetch && HasToken && Connected)
                {
                    var n = await FetchAsync(CancellationToken.None);
                    if (n > 0)
                        Toast.Show(Loc.N(n, "{0} neuer Wunsch vom Handy – siehe Wishlist.", "{0} neue Wünsche vom Handy – siehe Wishlist."), "Telegram", Toast.Kind.Info, translate: false);
                }
            }
            catch (Exception ex) { OnlineLog.Write("Telegram: " + ex.Message); }
            await Task.Delay(TimeSpan.FromMinutes(15));
        }
    }

    // ------------------------------------------------------------ Nachricht auswerten

    /// <summary>Link, Name und Zielpreis aus der Nachricht. Preis nur mit €/EUR oder „bis/max./Ziel“, damit
    /// Modellnummern wie „Behringer 2600“ nicht als Preis gelten.</summary>
    public static WishInboxItem Parse(string text)
    {
        var item = new WishInboxItem { Received = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), Text = text };
        var url = Regex.Match(text, @"https?://\S+", RegexOptions.IgnoreCase);
        var rest = text;
        if (url.Success)
        {
            item.Url = url.Value.TrimEnd('.', ',', ')', '>');
            rest = text.Remove(url.Index, url.Length);
        }
        var price = Regex.Match(rest, @"(?:(?:\b(?:bis|max\.?|maximal|ziel(?:preis)?|für|unter|up to|tot)|jusqu'à|jusqu’à)\s*)(\d{1,3}(?:\.\d{3})+|\d+)(?:,(\d{1,2}))?\s*(?:€|eur(?:o)?)?|(\d{1,3}(?:\.\d{3})+|\d+)(?:,(\d{1,2}))?\s*(?:€|eur(?:o)?\b)",
            RegexOptions.IgnoreCase);
        if (price.Success)
        {
            var whole = price.Groups[1].Success ? price.Groups[1].Value : price.Groups[3].Value;
            var cents = price.Groups[2].Success ? price.Groups[2].Value : price.Groups[4].Success ? price.Groups[4].Value : "";
            if (double.TryParse(whole.Replace(".", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out var v))
                item.Price = v + (cents.Length > 0 ? double.Parse("0." + cents, CultureInfo.InvariantCulture) : 0);
            rest = rest.Remove(price.Index, price.Length);
        }
        item.Name = Regex.Replace(rest, @"\s+", " ").Trim(' ', '-', ':', ',', '·');
        return item;
    }
}
