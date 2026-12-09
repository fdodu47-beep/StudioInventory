using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace StudioInventory.Services;

/// <summary>Einstellungen (in der SQLite-Tabelle meta). Der API-Key wird mit Windows-DPAPI verschlüsselt.</summary>
public static class AppSettings
{
    public static readonly (string Id, string Label)[] Models =
    {
        ("claude-sonnet-5-5", "Claude Sonnet 5.5 – empfohlen"),
        ("claude-haiku-5-5", "Claude Haiku 5.5 – günstig & schnell"),
        ("claude-opus-5-5", "Claude Opus 5.5 – besonders gründlich"),
    };

    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("StudioInventory.ApiKey.v1");

    // Secrets sind mit DPAPI an Windows-Benutzer und Rechner gebunden. Damit die Datenbank zwischen mehreren
    // Rechnern synchronisiert werden kann, wird pro Rechner ein eigener Eintrag gespeichert (key@RECHNERNAME).
    private static string MachineKey(string key) => key + "@" + Environment.MachineName.ToUpperInvariant();

    private static string Decrypt(string enc, byte[] entropy = null)
    {
        if (string.IsNullOrEmpty(enc)) return "";
        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(enc), entropy ?? Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch { return ""; }
    }

    private static string ReadSecret(string key)
    {
        var enc = App.Db.GetMeta(MachineKey(key));
        var v = Decrypt(enc);
        if (v.Length > 0) return v;
        // Übernahme aus Versionen vor 1.40.0 (anderer Schlüsselzusatz): einmal neu verschlüsseln
        v = Decrypt(enc, LegacyNames.OldEntropy);
        if (v.Length > 0) { WriteSecret(key, v); return v; }
        // Übernahme aus Versionen vor 1.3.0 (ein Eintrag ohne Rechnername)
        v = Decrypt(App.Db.GetMeta(key));
        if (v.Length == 0) v = Decrypt(App.Db.GetMeta(key), LegacyNames.OldEntropy);
        if (v.Length > 0)
        {
            WriteSecret(key, v);
            App.Db.SetMeta(key, "");
        }
        return v;
    }

    private static void WriteSecret(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) { App.Db.SetMeta(MachineKey(key), ""); return; }
        var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(value.Trim()), Entropy, DataProtectionScope.CurrentUser);
        App.Db.SetMeta(MachineKey(key), Convert.ToBase64String(bytes));
    }

    /// <summary>Claude-API-Key (verschlüsselt).</summary>
    public static string ApiKey
    {
        get => ReadSecret("claude_api_key");
        set => WriteSecret("claude_api_key", value);
    }

    /// <summary>Reverb Personal Access Token (verschlüsselt).</summary>
    public static string ReverbToken
    {
        get => ReadSecret("reverb_token");
        set => WriteSecret("reverb_token", value);
    }

    public static bool HasReverbToken => !string.IsNullOrWhiteSpace(ReverbToken);

    /// <summary>GitHub-Zugriffstoken für die Update-Prüfung (nur nötig, solange das Repository privat ist; verschlüsselt).</summary>
    public static string GitHubToken
    {
        get => ReadSecret("github_token");
        set => WriteSecret("github_token", value);
    }

    /// <summary>Zugangsschlüssel des eigenen Telegram-Bots für Wünsche vom Handy (ab 1.36.0, verschlüsselt pro Rechner).</summary>
    public static string TelegramToken
    {
        get => ReadSecret("telegram_token");
        set => WriteSecret("telegram_token", value);
    }

    /// <summary>Beim Start nach Updates suchen (pro Rechner, Standard: ja).</summary>
    public static bool UpdateCheck
    {
        get => App.Db.GetMeta(MachineKey("update_check")) != "0";
        set => App.Db.SetMeta(MachineKey("update_check"), value ? "1" : "0");
    }

    /// <summary>Übersprungene Version (kein Hinweis beim Start, bis eine neuere erscheint).</summary>
    public static string SkippedVersion
    {
        get => App.Db.GetMeta(MachineKey("update_skip")) ?? "";
        set => App.Db.SetMeta(MachineKey("update_skip"), value ?? "");
    }

    public static bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

    public static string Model
    {
        get { var m = App.Db.GetMeta("claude_model"); return string.IsNullOrWhiteSpace(m) ? Models[0].Id : m; }
        set => App.Db.SetMeta("claude_model", value ?? Models[0].Id);
    }

    public static bool WebSearch
    {
        get => App.Db.GetMeta("claude_websearch") != "0";
        set => App.Db.SetMeta("claude_websearch", value ? "1" : "0");
    }

    public static int MaxSearches
    {
        get => int.TryParse(App.Db.GetMeta("claude_max_searches"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n is >= 1 and <= 10 ? n : 5;
        set => App.Db.SetMeta("claude_max_searches", Math.Clamp(value, 1, 10).ToString(CultureInfo.InvariantCulture));
    }
}
