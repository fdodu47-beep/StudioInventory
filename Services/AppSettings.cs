using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace StudioInventory.Services;

/// <summary>Einstellungen (in der SQLite-Tabelle meta). Zugangsdaten werden mit Windows-DPAPI verschlüsselt.</summary>
public static class AppSettings
{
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

    /// <summary>Reverb Personal Access Token (verschlüsselt).</summary>
    public static string ReverbToken
    {
        get => ReadSecret("reverb_token");
        set => WriteSecret("reverb_token", value);
    }

    public static bool HasReverbToken => !string.IsNullOrWhiteSpace(ReverbToken);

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
}
