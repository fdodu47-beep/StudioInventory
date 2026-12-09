using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace StudioInventory.Services;

/// <summary>Ein Farbschema der Oberfläche: eingebaut (Themes/Colors.&lt;Id&gt;.xaml) oder als Datei im Ordner Skins.</summary>
public record Skin(string Id, string Name, string Description, string Bg, string Card, string Accent, string Text)
{
    /// <summary>Datei-Skin: Pfad der Datei (sonst null).</summary>
    public string File { get; init; }
    /// <summary>Datei-Skin: eingebauter Skin, auf dem er aufbaut.</summary>
    public string Base { get; init; }
    /// <summary>Datei-Skin: Farben (Schlüssel wie in der Datei, z. B. „Hintergrund“ oder „BgBrush“).</summary>
    public Dictionary<string, string> Colors { get; init; } = new();
    public string Decor { get; init; } = "";
    public string Font { get; init; } = "";
    public bool IsFile => File != null;
}

/// <summary>
/// Skins auswählen und live austauschen (pro Rechner). Ab 1.28.0 außerdem: eigene Skins als Datei (Projektordner\Skins),
/// eigene bzw. Windows-Akzentfarbe, automatischer Wechsel hell/dunkel (wie Windows oder nach Uhrzeit), Dekor und Schrift,
/// Studioname/Logo und PDF-Farben.
/// </summary>
public static class SkinManager
{
    public static readonly IReadOnlyList<Skin> BuiltIn = new[]
    {
        new Skin("StudioTeal", "Studio Teal", "Dunkel mit Türkis – das Original", "#0A1418", "#10212A", "#34D3BA", "#E6EFF1"),
        new Skin("Hell", "Hell (Tageslicht)", "Helle Flächen, dunkle Schrift", "#F2F5F6", "#FFFFFF", "#0B7F70", "#14262C"),
        new Skin("VintageAmp", "Vintage Amp", "Tolex-Braun, Creme und warmes Orange", "#17120F", "#211A15", "#E8913A", "#F2E6D3"),
        new Skin("Synthwave", "Synthwave", "Nachtviolett mit Neon-Pink und Cyan", "#120C24", "#1B1333", "#FF4FB3", "#F1EAFF"),
        new Skin("Aluminium", "Aluminium", "Gebürstetes Grau mit kühlem Blau", "#D2D6D9", "#E6E9EB", "#2A65A6", "#1B2227"),
        new Skin("Kontrast", "Hoher Kontrast", "Schwarz, Weiß und Gelb – kräftige Ränder, gut lesbar", "#000000", "#0B0B0B", "#FFD400", "#FFFFFF"),
    };

    /// <summary>Für ältere Aufrufe: eingebaute Skins.</summary>
    public static IReadOnlyList<Skin> All => BuiltIn;

    /// <summary>Eingebaute plus eigene Skins aus dem Ordner Skins.</summary>
    public static List<Skin> Available => BuiltIn.Concat(FileSkins()).ToList();

    public static string Current { get; private set; } = "StudioTeal";
    private static Skin _applied;

    /// <summary>Nach einem Skin-Wechsel (für Dekor, Logo usw.).</summary>
    public static event Action Changed;

    private static string LocalDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StudioInventory");
    private static string SettingsFile => Path.Combine(LocalDir, "skin.txt");
    private static string OptionsFile => Path.Combine(LocalDir, "skin-options.txt");

    // ------------------------------------------------------------ Optionen (pro Rechner)

    private static Dictionary<string, string> _opt;

    private static Dictionary<string, string> Options
    {
        get
        {
            if (_opt != null) return _opt;
            _opt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (System.IO.File.Exists(OptionsFile))
                    foreach (var line in System.IO.File.ReadAllLines(OptionsFile))
                    {
                        var i = line.IndexOf('=');
                        if (i > 0) _opt[line[..i].Trim()] = line[(i + 1)..].Trim();
                    }
            }
            catch { }
            return _opt;
        }
    }

    public static string Opt(string key, string def = "") => Options.TryGetValue(key, out var v) && v.Length > 0 ? v : def;

    public static void SetOpt(string key, string value)
    {
        Options[key] = value ?? "";
        try
        {
            Directory.CreateDirectory(LocalDir);
            System.IO.File.WriteAllLines(OptionsFile, Options.Select(kv => kv.Key + "=" + kv.Value));
        }
        catch { }
    }

    /// <summary>Akzentfarbe: „“ = wie Skin, „windows“ = Windows-Akzentfarbe, sonst #RRGGBB.</summary>
    public static string AccentOption { get => Opt("accent"); set { SetOpt("accent", value); Apply(Current, save: false); } }
    /// <summary>Automatischer Wechsel: „“ = aus, „windows“ = wie Windows, „time“ = nach Uhrzeit.</summary>
    public static string AutoMode { get => Opt("auto"); set { SetOpt("auto", value); CheckAuto(force: true); } }
    public static string AutoLight { get => Opt("autoLight", "Hell"); set { SetOpt("autoLight", value); CheckAuto(force: true); } }
    public static string AutoDark { get => Opt("autoDark", "StudioTeal"); set { SetOpt("autoDark", value); CheckAuto(force: true); } }
    public static int LightFrom => int.TryParse(Opt("lightFrom", "7"), out var h) ? Math.Clamp(h, 0, 23) : 7;
    public static int LightTo => int.TryParse(Opt("lightTo", "19"), out var h) ? Math.Clamp(h, 1, 24) : 19;
    /// <summary>Dekor: „“ = passend zum Skin, sonst knobs, tubes, grid, faders, off.</summary>
    public static string DecorOption { get => Opt("decor"); set { SetOpt("decor", value); Changed?.Invoke(); } }
    /// <summary>Schrift: „“ = Standard, sonst Name einer Schriftart.</summary>
    public static string FontOption { get => Opt("font"); set { SetOpt("font", value); ApplyFont(); } }

    public static readonly (string Id, string Label)[] Decors =
    {
        ("", "Passend zum Skin"), ("knobs", "Regler und LEDs"), ("tubes", "Röhren"), ("grid", "Raster mit Sonne"), ("faders", "Fader"), ("off", "Kein Dekor")
    };

    public static readonly string[] Fonts = { "", "Segoe UI", "Bahnschrift", "Calibri", "Arial", "Verdana", "Consolas" };

    /// <summary>Wirksames Dekor des aktuellen Skins.</summary>
    public static string Decor
    {
        get
        {
            if (DecorOption.Length > 0) return DecorOption;
            var s = _applied?.Id == Current ? _applied : Find(Current);
            if (s?.Decor is { Length: > 0 } d) return d;
            return (s?.Base ?? Current) switch { "VintageAmp" => "tubes", "Synthwave" => "grid", "Aluminium" => "faders", "Kontrast" => "off", _ => "knobs" };
        }
    }

    // ------------------------------------------------------------ Datei-Skins

    /// <summary>Ordner der eigenen Skins (Projektordner\Skins, gilt auf allen Rechnern).</summary>
    public static string SkinDir
    {
        get
        {
            try { return App.Db == null ? null : Path.Combine(FileLibrary.ProjectRoot, "Skins"); }
            catch { return null; }
        }
    }

    /// <summary>Anzeigenamen der Farb-Schlüssel in Skin-Dateien (deutsch, wie im Editor).</summary>
    public static readonly (string Key, string Brush)[] FriendlyKeys =
    {
        ("Hintergrund", "BgBrush"), ("Seitenleiste", "SidebarBrush"), ("Karten", "CardBrush"), ("Karten-Rand", "CardBorderBrush"),
        ("Trennlinie", "DividerBrush"), ("Eingabefeld", "InputBrush"), ("Popup", "PopupBrush"), ("Text", "TextBrush"),
        ("Text gedämpft", "TextMutedBrush"), ("Akzent", "AccentBrush"), ("Erfolg", "SuccessBrush"), ("Warnung", "WarningBrush"), ("Gefahr", "DangerBrush"),
    };

    private static List<Skin> FileSkins()
    {
        var list = new List<Skin>();
        var dir = SkinDir;
        if (dir == null || !Directory.Exists(dir)) return list;
        foreach (var f in Directory.GetFiles(dir, "*.txt").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            try { if (ParseFile(f) is Skin s) list.Add(s); } catch { }
        }
        return list;
    }

    public static Skin ParseFile(string file)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in System.IO.File.ReadAllLines(file))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var i = line.IndexOf('=');
            if (i <= 0) continue;
            map[line[..i].Trim()] = line[(i + 1)..].Trim();
        }
        var id = "file:" + Path.GetFileNameWithoutExtension(file);
        string Get(string k, string d = "") => map.TryGetValue(k, out var v) ? v : d;
        var baseId = Get("Basis", "StudioTeal");
        if (BuiltIn.All(b => b.Id != baseId)) baseId = "StudioTeal";
        var b0 = BuiltIn.First(b => b.Id == baseId);
        var colors = map.Where(kv => kv.Value.StartsWith('#') && TryColor(kv.Value, out _)).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
        string C(string friendly, string brush, string def) => colors.TryGetValue(friendly, out var v) ? v : colors.TryGetValue(brush, out var w) ? w : def;
        return new Skin(id, Get("Name", Path.GetFileNameWithoutExtension(file)), Get("Beschreibung", "Eigener Skin"),
            C("Hintergrund", "BgBrush", b0.Bg), C("Karten", "CardBrush", b0.Card), C("Akzent", "AccentBrush", b0.Accent), C("Text", "TextBrush", b0.Text))
        {
            File = file, Base = baseId, Colors = colors, Decor = Get("Dekor").ToLowerInvariant() switch
            {
                "regler" or "knobs" => "knobs", "röhren" or "tubes" => "tubes", "raster" or "grid" => "grid", "fader" or "faders" => "faders", "aus" or "off" => "off", _ => ""
            },
            Font = Get("Schrift")
        };
    }

    /// <summary>Skin-Datei schreiben (Editor). Liefert die Id.</summary>
    public static string SaveFile(string name, string description, string baseId, IDictionary<string, string> colors, string decor = "", string font = "")
    {
        var dir = SkinDir ?? throw new InvalidOperationException("Kein Projektordner.");
        Directory.CreateDirectory(dir);
        var safe = new string(name.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '-' : ch).ToArray()).Trim();
        if (safe.Length == 0) safe = "eigener-skin";
        var file = Path.Combine(dir, safe + ".txt");
        var lines = new List<string>
        {
            "# StudioInventory – eigener Skin. Farben als #RRGGBB; nicht genannte Farben kommen vom Basis-Skin.",
            "Name = " + name, "Beschreibung = " + description, "Basis = " + baseId,
        };
        if (!string.IsNullOrEmpty(decor)) lines.Add("Dekor = " + decor);
        if (!string.IsNullOrEmpty(font)) lines.Add("Schrift = " + font);
        lines.Add("");
        foreach (var kv in colors) lines.Add(kv.Key + " = " + kv.Value);
        System.IO.File.WriteAllLines(file, lines, new System.Text.UTF8Encoding(false));
        WriteSkinReadme(dir);
        return "file:" + safe;
    }

    private static void WriteSkinReadme(string dir)
    {
        var f = Path.Combine(dir, "LIESMICH.txt");
        if (System.IO.File.Exists(f)) return;
        System.IO.File.WriteAllText(f,
@"StudioInventory – eigene Skins
=================================

Jede .txt-Datei in diesem Ordner ist ein Skin und erscheint in Einstellungen → Erscheinungsbild.
Der Ordner liegt im Projektordner und gilt damit auf allen Rechnern; Updates ändern ihn nicht.

  Name = Mein Studio
  Beschreibung = Dunkelblau mit Orange
  Basis = StudioTeal          (StudioTeal, Hell, VintageAmp, Synthwave, Aluminium, Kontrast)
  Dekor = Röhren              (Regler, Röhren, Raster, Fader, Aus – optional)
  Schrift = Bahnschrift       (optional)

  Hintergrund = #0B1220
  Seitenleiste = #0D1526
  Karten = #121C30
  Text = #E8EEF8
  Akzent = #FF8A3D            (daraus werden Knöpfe, Auswahl, Logo usw. abgeleitet)

Weitere Schlüssel: Karten-Rand, Trennlinie, Eingabefeld, Popup, Text gedämpft, Erfolg, Warnung, Gefahr –
oder jeder Name aus den eingebauten Farbdateien (z. B. NavHoverBrush). Am einfachsten: „Eigenen Skin erstellen …“.
", new System.Text.UTF8Encoding(false));
    }

    public static Skin Find(string id) => Available.FirstOrDefault(s => s.Id == id);

    // ------------------------------------------------------------ Anwenden

    /// <summary>Beim Start: gespeicherten Skin anwenden (Datei-Skins erst nach dem Öffnen der Datenbank, siehe <see cref="Init"/>).</summary>
    public static void ApplySaved()
    {
        try
        {
            ApplyFont();
            var id = System.IO.File.Exists(SettingsFile) ? System.IO.File.ReadAllText(SettingsFile).Trim() : "StudioTeal";
            if (BuiltIn.Any(s => s.Id == id)) Apply(id, save: false);
            else Apply("StudioTeal", save: false);   // Datei-Skin folgt in Init()
        }
        catch { /* Standard-Skin behalten */ }
    }

    private static DispatcherTimer _autoTimer;

    /// <summary>Nach dem Öffnen der Datenbank: Datei-Skins verfügbar, automatischer Wechsel startet.</summary>
    public static void Init()
    {
        try
        {
            var id = System.IO.File.Exists(SettingsFile) ? System.IO.File.ReadAllText(SettingsFile).Trim() : "";
            if (id.StartsWith("file:") && Find(id) != null) Apply(id, save: false);
            var dir = SkinDir;
            if (dir != null && Directory.Exists(dir)) WriteSkinReadme(dir);
        }
        catch { }
        CheckAuto(force: true);
        _autoTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _autoTimer.Tick += (_, _) => CheckAuto(force: false);
        _autoTimer.Start();
    }

    /// <summary>Automatischer Wechsel: passenden hellen bzw. dunklen Skin wählen.</summary>
    public static void CheckAuto(bool force)
    {
        var mode = Opt("auto");
        if (mode.Length == 0) return;
        bool light = mode == "windows" ? WindowsUsesLight() : (DateTime.Now.Hour >= LightFrom && DateTime.Now.Hour < LightTo);
        var target = light ? Opt("autoLight", "Hell") : Opt("autoDark", "StudioTeal");
        if (Find(target) == null) return;
        if (target == Current && !force) return;
        if (target != Current)
        {
            Apply(target, save: false);
            MainWindow.Instance?.ReloadPage();
        }
    }

    private static bool WindowsUsesLight()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is int v && v == 1;
        }
        catch { return false; }
    }

    /// <summary>Farb-Wörterbuch austauschen; alle DynamicResource-Bezüge färben sich sofort um.</summary>
    public static void Apply(string id, bool save = true) => Apply(Find(id) ?? BuiltIn.First(), save);

    /// <summary>Vorschau im Skin-Editor: Skin anwenden, ohne ihn zu speichern.</summary>
    public static void Preview(Skin skin) => Apply(skin, false);

    private static void Apply(Skin skin, bool save)
    {
        var baseId = skin.IsFile ? skin.Base : skin.Id;
        var dicts = Application.Current.Resources.MergedDictionaries;
        var src = new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/Colors.{baseId}.xaml", UriKind.Absolute) };
        // eigene Kopie, damit einzelne Farben ersetzt werden können
        var fresh = new ResourceDictionary();
        foreach (var key in src.Keys) fresh[key] = src[key];

        if (skin.IsFile)
        {
            foreach (var (friendly, brush) in FriendlyKeys)
                if (brush != "AccentBrush" && skin.Colors.TryGetValue(friendly, out var hex) && TryColor(hex, out var c)) fresh[brush] = Solid(c);
            foreach (var kv in skin.Colors)
                if (kv.Key.EndsWith("Brush") && TryColor(kv.Value, out var c)) fresh[kv.Key] = Solid(c);
            if ((skin.Colors.TryGetValue("Akzent", out var a) || skin.Colors.TryGetValue("AccentBrush", out a)) && TryColor(a, out var ac))
                DeriveAccent(fresh, ac);
        }
        var acc = Opt("accent");
        if (acc == "windows") DeriveAccent(fresh, WindowsAccent());
        else if (acc.StartsWith('#') && TryColor(acc, out var oc)) DeriveAccent(fresh, oc);

        // Kopf: eigenes Dekor-Glimmen in der Akzentfarbe
        int idx = -1;
        for (int i = 0; i < dicts.Count; i++)
            if (dicts[i].Contains("BgBrush") && dicts[i].Contains("AccentBrush")) { idx = i; break; }
        if (idx >= 0) dicts[idx] = fresh;
        else dicts.Insert(0, fresh);
        Current = skin.Id;
        _applied = skin;
        if (skin.IsFile || !string.IsNullOrEmpty(skin.Font)) ApplyFont();
        Changed?.Invoke();
        if (!save) return;
        try
        {
            Directory.CreateDirectory(LocalDir);
            System.IO.File.WriteAllText(SettingsFile, skin.Id);
        }
        catch { /* Auswahl gilt dann nur bis zum Beenden */ }
    }

    private static void ApplyFont()
    {
        try
        {
            var f = Opt("font");
            if (f.Length == 0 && Current.StartsWith("file:")) f = Find(Current)?.Font ?? "";
            Application.Current.Resources["UiFont"] = new FontFamily(f.Length > 0 ? f + ", Segoe UI" : "Segoe UI Variable Text, Segoe UI");
        }
        catch { }
    }

    // ------------------------------------------------------------ Farben

    public static Color WindowsAccent()
    {
        try { var c = SystemParameters.WindowGlassColor; return Color.FromRgb(c.R, c.G, c.B); }
        catch { return Color.FromRgb(0x00, 0x78, 0xD4); }
    }

    public static bool TryColor(string s, out Color c)
    {
        c = default;
        try
        {
            if (string.IsNullOrWhiteSpace(s)) return false;
            var o = ColorConverter.ConvertFromString(s.Trim());
            if (o is Color col) { c = col; return true; }
        }
        catch { }
        return false;
    }

    public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    private static SolidColorBrush Solid(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    public static double Luminance(Color c)
    {
        static double F(byte v) { var x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
        return 0.2126 * F(c.R) + 0.7152 * F(c.G) + 0.0722 * F(c.B);
    }

    public static Color Mix(Color a, Color b, double t) => Color.FromArgb(255,
        (byte)Math.Round(a.R + (b.R - a.R) * t), (byte)Math.Round(a.G + (b.G - a.G) * t), (byte)Math.Round(a.B + (b.B - a.B) * t));

    private static Color ColorOf(ResourceDictionary d, string key, Color def) => d[key] is SolidColorBrush b ? b.Color : def;

    private static LinearGradientBrush Linear(Color a, Color b, Point end)
    {
        var g = new LinearGradientBrush(a, b, new Point(0, 0), end);
        g.Freeze();
        return g;
    }

    /// <summary>Akzentfarbe und alle davon abgeleiteten Flächen (Auswahl, Knöpfe, Logo, Pillen) setzen.</summary>
    public static void DeriveAccent(ResourceDictionary d, Color c)
    {
        var bg = ColorOf(d, "BgBrush", Colors.Black);
        var card = ColorOf(d, "CardBrush", bg);
        bool dark = Luminance(bg) < 0.25;
        var soft = dark ? Mix(c, Colors.White, 0.4) : Mix(c, Colors.Black, 0.25);
        d["AccentColor"] = c;
        d["AccentBrush"] = Solid(c);
        d["AccentSoftBrush"] = Solid(soft);
        d["AccentBorderBrush"] = Solid(c);
        d["PrimaryBorderBrush"] = Solid(dark ? Mix(c, Colors.White, 0.15) : c);
        d["WaveBrush"] = Solid(c);
        d["AccentDimBrush"] = Solid(Mix(c, bg, 0.75));
        d["PillBgBrush"] = Solid(Mix(c, card, 0.8));
        d["PillBorderBrush"] = Solid(Mix(c, card, 0.45));
        d["PillTextBrush"] = Solid(dark ? Mix(c, Colors.White, 0.7) : Mix(c, Colors.Black, 0.5));
        d["LedBrush"] = Solid(Color.FromArgb(0x50, c.R, c.G, c.B));
        d["OnAccentBrush"] = Solid(Luminance(c) > 0.35 ? Color.FromRgb(0x10, 0x14, 0x16) : Colors.White);
        d["NavSelectedBrush"] = Linear(Mix(c, card, dark ? 0.45 : 0.75), Mix(c, card, dark ? 0.65 : 0.85), new Point(1, 0));
        d["SelectedCardBrush"] = Linear(Mix(c, card, dark ? 0.6 : 0.8), Mix(c, card, dark ? 0.78 : 0.9), new Point(1, 1));
        d["PrimaryButtonBrush"] = Linear(Mix(c, Colors.Black, 0.12), Mix(c, Colors.Black, 0.35), new Point(1, 1));
        d["LogoBrush"] = Linear(Mix(c, Colors.White, 0.2), Mix(c, Colors.Black, 0.3), new Point(1, 1));
        d["AccentBarBrush"] = Linear(Mix(c, Colors.White, 0.25), Mix(c, Colors.Black, 0.3), new Point(0, 1));
        var glow = new RadialGradientBrush { Center = new Point(0.82, 0), GradientOrigin = new Point(0.82, 0), RadiusX = 0.55, RadiusY = 1.1 };
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0x33, c.R, c.G, c.B), 0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0x10, c.R, c.G, c.B), 0.45));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, bg.R, bg.G, bg.B), 1));
        glow.Freeze();
        d["HeaderGlowBrush"] = glow;
        d["SidebarGlowBrush"] = Linear(Color.FromArgb(0x1A, c.R, c.G, c.B), Color.FromArgb(0, bg.R, bg.G, bg.B), new Point(0, 1));
    }

    // ------------------------------------------------------------ PDF-Farben und Studio-Branding (in der Datenbank, gilt auf allen Rechnern)

    private static readonly Color PdfTeal = Color.FromRgb(0x13, 0x88, 0x7A);

    /// <summary>PDF-Akzent: Standard (Teal) oder Akzentfarbe des Skins (für weißes Papier abgedunkelt).</summary>
    public static Brush PdfAccent
    {
        get
        {
            var c = PdfTeal;
            try
            {
                if (App.Db?.GetMeta("pdf_accent") == "skin" && Application.Current.TryFindResource("AccentBrush") is SolidColorBrush b)
                {
                    c = b.Color;
                    while (Luminance(c) > 0.22) c = Mix(c, Colors.Black, 0.15);
                }
            }
            catch { }
            return Solid(c);
        }
    }

    public static Brush PdfHeadBg => Solid(Mix(((SolidColorBrush)PdfAccent).Color, Colors.White, 0.9));

    public static string BrandName
    {
        get { try { var v = App.Db?.GetMeta("brand_name"); return string.IsNullOrWhiteSpace(v) ? "Fred Urb" : v; } catch { return "Fred Urb"; } }
        set => App.Db.SetMeta("brand_name", value?.Trim() ?? "");
    }

    public static string BrandSub
    {
        get { try { var v = App.Db?.GetMeta("brand_sub"); return string.IsNullOrWhiteSpace(v) ? "Studio Inventar" : v; } catch { return "Studio Inventar"; } }
        set => App.Db.SetMeta("brand_sub", value?.Trim() ?? "");
    }

    public static string BrandShort
    {
        // Leer = DoeKlong-Symbol. Ein bis 1.39 gespeichertes altes Standard-Kürzel gilt ebenfalls als leer.
        get { try { var v = App.Db?.GetMeta("brand_short")?.Trim(); return string.IsNullOrEmpty(v) || LegacyNames.IsOldDefaultShort(v) ? "" : v; } catch { return ""; } }
        set => App.Db.SetMeta("brand_short", value?.Trim() ?? "");
    }

    /// <summary>Eigenes Logo (Bilddatei im Datenordner) oder null.</summary>
    public static string BrandLogo
    {
        get
        {
            try
            {
                var v = App.Db?.GetMeta("brand_logo");
                if (string.IsNullOrWhiteSpace(v)) return null;
                var p = Path.IsPathRooted(v) ? v : Path.Combine(App.Db.DataDir, v);
                return System.IO.File.Exists(p) ? p : null;
            }
            catch { return null; }
        }
    }

    /// <summary>Logo-Datei in den Datenordner kopieren (Data\branding) und merken; null entfernt das Logo.</summary>
    public static void SetBrandLogo(string source)
    {
        if (string.IsNullOrEmpty(source)) { App.Db.SetMeta("brand_logo", ""); Changed?.Invoke(); return; }
        var dir = Path.Combine(App.Db.DataDir, "branding");
        Directory.CreateDirectory(dir);
        var dest = Path.Combine(dir, "logo" + Path.GetExtension(source).ToLowerInvariant());
        System.IO.File.Copy(source, dest, true);
        App.Db.SetMeta("brand_logo", Path.GetRelativePath(App.Db.DataDir, dest));
        Changed?.Invoke();
    }

    /// <summary>Studioname gesetzt (nicht der Standard)?</summary>
    public static bool HasOwnBrand
    {
        get { try { return !string.IsNullOrWhiteSpace(App.Db?.GetMeta("brand_name")); } catch { return false; } }
    }

    public static void NotifyChanged() => Changed?.Invoke();

    /// <summary>„F R E D   U R B“: Buchstaben gesperrt, Wortabstand dreifach.</summary>
    public static string Spaced(string s) =>
        string.Join("   ", (s ?? "").ToUpper(CultureInfo.CurrentCulture).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => string.Join(" ", w.ToCharArray())));
}
