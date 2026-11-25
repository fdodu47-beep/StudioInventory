using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using FUStudioInventar.Models;

namespace FUStudioInventar.Helpers;

public static class ImageLoader
{
    public static BitmapImage Load(string path, int decodeWidth = 0)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (decodeWidth > 0) bi.DecodePixelWidth = decodeWidth;
            bi.UriSource = new Uri(path, UriKind.Absolute);
            bi.EndInit();
            bi.Freeze();
            return bi;
        }
        catch
        {
            return null;
        }
    }
}

public class PathToImageConverter : IValueConverter
{
    public int DecodeWidth { get; set; } = 520;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => ImageLoader.Load(value as string, DecodeWidth);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Leer/null/0/false → Visible (bzw. umgekehrt mit Invert).</summary>
public class EmptyToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool empty = value switch
        {
            null => true,
            string s => string.IsNullOrWhiteSpace(s),
            int i => i == 0,
            bool b => !b,
            System.Collections.ICollection c => c.Count == 0,
            _ => false
        };
        bool visible = Invert ? !empty : empty;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public static class Shell
{
    /// <summary>Kleinanzeigen-Suche (deutschlandweit) im Browser öffnen, z. B. „Behringer X Air XR18“ → kleinanzeigen.de/s-behringer-x-air-xr18/k0.</summary>
    public static void OpenKleinanzeigen(string manufacturer, string name)
    {
        var q = (name ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(manufacturer) && !q.StartsWith(manufacturer.Trim(), StringComparison.OrdinalIgnoreCase))
            q = manufacturer.Trim() + " " + q;
        var slug = System.Text.RegularExpressions.Regex.Replace(q.ToLowerInvariant(), @"[^a-z0-9äöüß]+", "-").Trim('-');
        if (slug.Length == 0) return;
        Open("https://www.kleinanzeigen.de/s-" + Uri.EscapeDataString(slug) + "/k0");
    }

    public static void Open(string target)
    {
        if (string.IsNullOrWhiteSpace(target)) return;
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Konnte nicht geöffnet werden:\n" + target + "\n\n" + ex.Message, "FU Studio Inventar",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    public static void ShowInExplorer(string file)
    {
        if (!File.Exists(file)) { Open(Path.GetDirectoryName(file)); return; }
        try { Process.Start("explorer.exe", "/select,\"" + file + "\""); } catch { }
    }
}

/// <summary>Kopiert importierte Dateien in den Datenordner der App.</summary>
public static class FileStore
{
    public static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp" };

    public static bool IsImage(string path) => ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    public static string CopyImage(long deviceId, string source)
    {
        var dir = Path.Combine(App.Db.ImagesDir, deviceId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(dir);
        var dest = Path.Combine(dir, Guid.NewGuid().ToString("N").Substring(0, 12) + Path.GetExtension(source).ToLowerInvariant());
        File.Copy(source, dest, false);
        return dest;
    }

    public static string SaveImageBytes(long deviceId, byte[] bytes, string extension)
    {
        var dir = Path.Combine(App.Db.ImagesDir, deviceId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(dir);
        var ext = string.IsNullOrWhiteSpace(extension) ? ".jpg" : extension;
        var dest = Path.Combine(dir, Guid.NewGuid().ToString("N").Substring(0, 12) + ext);
        File.WriteAllBytes(dest, bytes);
        return dest;
    }

    public static byte[] EncodePng(BitmapSource source)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(source));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    public static DeviceDocument CopyDocument(long deviceId, string source)
    {
        var dir = Path.Combine(App.Db.FilesDir, deviceId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(dir);
        var name = Path.GetFileName(source);
        var dest = Path.Combine(dir, name);
        int n = 2;
        while (File.Exists(dest))
            dest = Path.Combine(dir, Path.GetFileNameWithoutExtension(name) + $" ({n++})" + Path.GetExtension(name));
        File.Copy(source, dest, false);

        var lower = name.ToLowerInvariant();
        string type = "Dokument";
        if (lower.Contains("bedienung") || lower.Contains("anleitung") || lower.Contains("manual") || lower.Contains("handbuch") || lower.Contains("user")) type = "Handbuch";
        else if (lower.Contains("reference") || lower.Contains("referenz")) type = "Referenz";
        else if (lower.Contains("sound") || lower.Contains("preset") || lower.Contains("patch")) type = "Preset-Übersicht";
        else if (lower.Contains("rechnung") || lower.Contains("invoice") || lower.Contains("beleg") || lower.Contains("quittung")) type = "Rechnung";
        else if (lower.Contains("quick") || lower.Contains("kurz")) type = "Kurzanleitung";
        else if (lower.Contains("garantie") || lower.Contains("warranty")) type = "Garantie";

        string lang = "";
        if (lower.Contains("_de") || lower.Contains("-de") || lower.Contains("deutsch") || lower.Contains("german")) lang = "Deutsch";
        else if (lower.Contains("_en") || lower.Contains("-en") || lower.Contains("english") || lower.Contains("englisch")) lang = "Englisch";

        return new DeviceDocument
        {
            DeviceId = deviceId,
            Title = name,
            Path = dest,
            DocType = type,
            Language = lang,
            SizeBytes = new FileInfo(dest).Length,
            AddedAt = DateTime.Now
        };
    }
}

/// <summary>Notizen werden als FlowDocument-XAML gespeichert (Fett, Kursiv, Listen ...).</summary>
public static class RichNotes
{
    public static void LoadInto(FlowDocument doc, string notes)
    {
        doc.Blocks.Clear();
        if (string.IsNullOrEmpty(notes)) return;
        if (notes.TrimStart().StartsWith("<", StringComparison.Ordinal))
        {
            try
            {
                var range = new TextRange(doc.ContentStart, doc.ContentEnd);
                using var ms = new MemoryStream(Encoding.UTF8.GetBytes(notes));
                range.Load(ms, DataFormats.Xaml);
                return;
            }
            catch { doc.Blocks.Clear(); }
        }
        foreach (var line in notes.Replace("\r", "").Split('\n'))
            doc.Blocks.Add(new Paragraph(new Run(line)));
    }

    public static string Save(FlowDocument doc)
    {
        var range = new TextRange(doc.ContentStart, doc.ContentEnd);
        if (string.IsNullOrWhiteSpace(range.Text)) return "";
        using var ms = new MemoryStream();
        range.Save(ms, DataFormats.Xaml);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    public static string ToPlainText(string notes)
    {
        if (string.IsNullOrEmpty(notes)) return "";
        if (!notes.TrimStart().StartsWith("<", StringComparison.Ordinal)) return notes;
        var doc = new FlowDocument();
        LoadInto(doc, notes);
        return new TextRange(doc.ContentStart, doc.ContentEnd).Text.Trim();
    }
}
