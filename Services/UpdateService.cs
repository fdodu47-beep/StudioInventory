using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;

namespace StudioInventory.Services;

/// <summary>
/// Update-Prüfung gegen die Releases im GitHub-Repository (ab 1.32.0). Beim Start im Hintergrund; ist eine neuere
/// Version da, kann sie direkt installiert werden:
/// <list type="bullet">
/// <item>per Installer installiert (unins000.exe neben der EXE): neues Setup laden und still ausführen
///   (gleicher Modus: alle Benutzer bzw. nur dieser Benutzer); danach startet das Programm neu,</item>
/// <item>einzelne EXE: neue EXE neben die alte laden, nach dem Beenden austauschen und neu starten.</item>
/// </list>
/// Solange das Repository privat ist, braucht die Abfrage ein GitHub-Zugriffstoken (Einstellungen → Updates).
/// </summary>
public static class UpdateService
{
    public const string Owner = "fdodu47-beep";
    public const string RepoName = "StudioInventory";
    /// <summary>Repository der Releases. Solange es auf GitHub noch unter dem alten Namen liegt, wird dieser genommen.</summary>
    public static string Repo { get; private set; } = RepoName;

    public sealed record Asset(long Id, string Name, long Size);

    public sealed class Release
    {
        public Version Version { get; init; } = new(0, 0, 0);
        public string Tag { get; init; } = "";
        public string Notes { get; init; } = "";
        public string Url { get; init; } = "";
        public DateTime? Published { get; init; }
        public List<Asset> Assets { get; init; } = new();
        public Asset Setup => Assets.FirstOrDefault(a => a.Name.StartsWith("StudioInventory_Setup_", StringComparison.OrdinalIgnoreCase) && a.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
        public Asset Sums => Assets.FirstOrDefault(a => a.Name.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase));
        public Asset Exe => Assets.FirstOrDefault(a => a.Name.StartsWith("StudioInventory_v", StringComparison.OrdinalIgnoreCase) && a.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
    }

    public sealed class CheckResult
    {
        public Release Latest { get; init; }
        public string Error { get; init; }
        public bool IsNewer => Latest != null && Latest.Version > Current;
    }

    public static Version Current
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }
    }

    public static string CurrentText => $"{Current.Major}.{Current.Minor}.{Current.Build}";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var h = new HttpClientHandler { AllowAutoRedirect = true, AutomaticDecompression = DecompressionMethods.All };
        var c = new HttpClient(h) { Timeout = TimeSpan.FromMinutes(10) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("StudioInventory/" + CurrentText);
        c.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        return c;
    }

    private static HttpRequestMessage Request(string url, string accept)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        var token = "";
        try { token = AppSettings.GitHubToken; } catch { }
        if (!string.IsNullOrWhiteSpace(token)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
        return req;
    }

    /// <summary>Wie das Programm installiert ist.</summary>
    public static bool IsInstalled
    {
        get
        {
            var dir = Path.GetDirectoryName(Environment.ProcessPath ?? "") ?? "";
            return dir.Length > 0 && File.Exists(Path.Combine(dir, "unins000.exe"));
        }
    }

    /// <summary>Für alle Benutzer installiert (unter „Programme“).</summary>
    public static bool IsAllUsers
    {
        get
        {
            var exe = Environment.ProcessPath ?? "";
            foreach (var pf in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
            {
                var root = Environment.GetFolderPath(pf);
                if (root.Length > 0 && exe.StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }

    public static async Task<CheckResult> CheckAsync(CancellationToken ct = default)
    {
        try
        {
            var req = Request($"https://api.github.com/repos/{Owner}/{Repo}/releases/latest", "application/vnd.github+json");
            var resp = await Http.SendAsync(req, ct).ConfigureAwait(false);
            if (resp.StatusCode == HttpStatusCode.NotFound && Repo == RepoName)
            {
                // Repository noch nicht umbenannt? Dann unter dem alten Namen nachsehen.
                var req2 = Request($"https://api.github.com/repos/{Owner}/{LegacyNames.OldFolder}/releases/latest", "application/vnd.github+json");
                var resp2 = await Http.SendAsync(req2, ct).ConfigureAwait(false);
                if (resp2.IsSuccessStatusCode) { req.Dispose(); resp.Dispose(); req = req2; resp = resp2; Repo = LegacyNames.OldFolder; }
                else { req2.Dispose(); resp2.Dispose(); }
            }
            using var reqUse = req;
            using var respUse = resp;
            if (resp.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return new CheckResult
                {
                    Error = string.IsNullOrWhiteSpace(SafeToken())
                        ? Loc.T("Das Repository ist nicht öffentlich erreichbar. Trage unter Einstellungen → Updates ein GitHub-Zugriffstoken ein.")
                        : Loc.F("GitHub hat die Anfrage abgelehnt ({0}). Bitte das Zugriffstoken prüfen.", (int)resp.StatusCode)
                };
            if (!resp.IsSuccessStatusCode) return new CheckResult { Error = Loc.F("GitHub antwortet mit Fehler {0}.", (int)resp.StatusCode) };

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            var r = doc.RootElement;
            var tag = r.GetProperty("tag_name").GetString() ?? "";
            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var ver)) return new CheckResult { Error = Loc.F("Unbekannte Versionsangabe „{0}“.", tag) };
            var assets = new List<Asset>();
            if (r.TryGetProperty("assets", out var arr))
                foreach (var a in arr.EnumerateArray())
                    assets.Add(new Asset(a.GetProperty("id").GetInt64(), a.GetProperty("name").GetString() ?? "", a.TryGetProperty("size", out var s) ? s.GetInt64() : 0));
            return new CheckResult
            {
                Latest = new Release
                {
                    Version = new Version(ver.Major, ver.Minor, Math.Max(0, ver.Build)),
                    Tag = tag,
                    Notes = r.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "",
                    Url = r.TryGetProperty("html_url", out var u) ? u.GetString() ?? "" : "",
                    Published = r.TryGetProperty("published_at", out var pa) && pa.ValueKind == JsonValueKind.String && DateTime.TryParse(pa.GetString(), out var d) ? d : null,
                    Assets = assets
                }
            };
        }
        catch (OperationCanceledException) { return new CheckResult { Error = Loc.T("Zeitüberschreitung bei der Update-Prüfung.") }; }
        catch (HttpRequestException ex) { return new CheckResult { Error = Loc.F("Keine Verbindung zu GitHub: {0}", ex.Message) }; }
        catch (Exception ex) { return new CheckResult { Error = ex.Message }; }
    }

    private static string SafeToken()
    {
        try { return AppSettings.GitHubToken; } catch { return ""; }
    }

    /// <summary>Datei eines Releases herunterladen (mit Fortschritt 0…1).</summary>
    public static async Task DownloadAsync(Asset asset, string target, IProgress<double> progress, CancellationToken ct)
    {
        using var req = Request($"https://api.github.com/repos/{Owner}/{Repo}/releases/assets/{asset.Id}", "application/octet-stream");
        using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
        var total = resp.Content.Headers.ContentLength ?? asset.Size;
        var tmp = target + ".part";
        await using (var src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
        await using (var dst = File.Create(tmp))
        {
            var buf = new byte[1 << 16];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(false);
                done += n;
                if (total > 0) progress?.Report((double)done / total);
            }
        }
        if (File.Exists(target)) File.Delete(target);
        File.Move(tmp, target);
    }

    /// <summary>Prüfsumme (SHA-256) aus SHA256SUMS.txt des Releases mit der geladenen Datei vergleichen.
    /// Gibt null zurück, wenn sie passt, sonst eine Fehlermeldung (die Datei wird dann gelöscht).</summary>
    public static async Task<string> VerifyAsync(Release rel, Asset asset, string file, CancellationToken ct)
    {
        if (rel.Sums is not { } sums) return Loc.T("Das Release enthält keine Prüfsummen (SHA256SUMS.txt) – das Update wird aus Sicherheitsgründen nicht installiert.");
        using var req = Request($"https://api.github.com/repos/{Owner}/{Repo}/releases/assets/{sums.Id}", "application/octet-stream");
        using var resp = await Http.SendAsync(req, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
        var text = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        string expected = null;
        foreach (var line in text.Replace("\r", "").Split('\n'))
        {
            var parts = line.Trim().Split(new[] { ' ', '*' }, 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && parts[1].Trim().TrimStart('*').Equals(asset.Name, StringComparison.OrdinalIgnoreCase)) expected = parts[0].Trim().ToLowerInvariant();
        }
        if (expected == null) return Loc.F("Für „{0}“ steht keine Prüfsumme im Release.", asset.Name);
        string actual;
        await using (var fs = File.OpenRead(file))
            actual = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(fs, ct).ConfigureAwait(false)).ToLowerInvariant();
        if (actual != expected)
        {
            try { File.Delete(file); } catch { }
            return Loc.T("Die Prüfsumme (SHA-256) der geladenen Datei stimmt nicht – die Datei wurde gelöscht und nicht installiert.");
        }
        // Ist das laufende Programm digital signiert, muss das Update mit demselben Zertifikat signiert sein.
        var own = SignerThumbprint(Environment.ProcessPath);
        if (own == null) return null;
        var other = SignerThumbprint(file);
        if (string.Equals(own, other, StringComparison.OrdinalIgnoreCase)) return null;
        try { File.Delete(file); } catch { }
        return Loc.T("Das Update ist nicht mit dem Zertifikat dieses Programms signiert – die Datei wurde gelöscht und nicht installiert.");
    }

    /// <summary>Fingerabdruck des Zertifikats, mit dem eine Datei signiert ist, oder null (nicht signiert).</summary>
    public static string SignerThumbprint(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            using var c = new System.Security.Cryptography.X509Certificates.X509Certificate2(
                System.Security.Cryptography.X509Certificates.X509Certificate.CreateFromSignedFile(path));
            return c.Thumbprint;
        }
        catch { return null; }
    }

    /// <summary>Installiert das heruntergeladene Update und beendet das Programm. Gibt eine Fehlermeldung zurück oder null.</summary>
    public static async Task<string> InstallAsync(Release rel, IProgress<double> progress, CancellationToken ct)
    {
        if (IsInstalled)
        {
            if (rel.Setup is not { } setup) return Loc.T("Das Release enthält keinen Installer.");
            var dir = Path.Combine(Path.GetTempPath(), "StudioInventory-Update");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, setup.Name);
            await DownloadAsync(setup, file, progress, ct);
            if (await VerifyAsync(rel, setup, file, ct) is string bad) return bad;
            var lang = Loc.Current switch { "en" => "en", "fr" => "fr", "nl" => "nl", _ => "de" };
            var args = $"/SILENT /SP- /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /LANG={lang} " + (IsAllUsers ? "/ALLUSERS" : "/CURRENTUSER");
            Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true });
            return null;
        }

        if (rel.Exe is not { } exeAsset) return Loc.T("Das Release enthält keine Programmdatei.");
        var exe = Environment.ProcessPath ?? "";
        var exeDir = Path.GetDirectoryName(exe) ?? "";
        var fresh = Path.Combine(exeDir, Path.GetFileNameWithoutExtension(exe) + ".update.exe");
        try { await DownloadAsync(exeAsset, fresh, progress, ct); }
        catch (UnauthorizedAccessException) { return Loc.F("Keine Schreibrechte im Programmordner:\n{0}", exeDir); }
        if (await VerifyAsync(rel, exeAsset, fresh, ct) is string bad2) return bad2;
        // nach dem Beenden austauschen und neu starten
        var pid = Environment.ProcessId;
        string Q(string s) => "'" + s.Replace("'", "''") + "'";
        var ps = $"$ErrorActionPreference='SilentlyContinue'; Wait-Process -Id {pid} -Timeout 120; Start-Sleep -Milliseconds 800; " +
                 $"for($i=0;$i -lt 20;$i++){{ try {{ Move-Item -LiteralPath {Q(fresh)} -Destination {Q(exe)} -Force -ErrorAction Stop; break }} catch {{ Start-Sleep -Milliseconds 500 }} }}; " +
                 $"Start-Process -FilePath {Q(exe)}";
        Process.Start(new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command \"{ps.Replace("\"", "\\\"")}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        });
        return null;
    }
}
