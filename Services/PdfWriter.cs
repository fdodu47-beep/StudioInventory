using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FUStudioInventar.Services;

/// <summary>
/// Erzeugt aus einem FlowDocument direkt eine PDF-Datei (A4), ohne Druckertreiber.
/// Jede Seite wird in hoher Auflösung gerendert und als JPEG-Bild eingebettet.
/// </summary>
public static class PdfWriter
{
    /// <summary>A4 in WPF-Einheiten (1/96 Zoll).</summary>
    public const double PageWidth = 793.7, PageHeight = 1122.5;

    /// <summary>Bereitet das Dokument für A4 vor und liefert den Seitenumbruch.</summary>
    public static DocumentPaginator Paginate(FlowDocument doc)
    {
        doc.PageWidth = PageWidth;
        doc.PageHeight = PageHeight;
        doc.ColumnWidth = PageWidth;
        var paginator = ((IDocumentPaginatorSource)doc).DocumentPaginator;
        paginator.PageSize = new Size(PageWidth, PageHeight);
        paginator.ComputePageCount();
        return paginator;
    }

    /// <summary>Rendert eine Seite als Bild (weißer Hintergrund).</summary>
    public static BitmapSource RenderPage(DocumentPaginator paginator, int index, double dpi)
    {
        var page = paginator.GetPage(index);
        int w = (int)Math.Round(PageWidth * dpi / 96.0), h = (int)Math.Round(PageHeight * dpi / 96.0);
        var bmp = new RenderTargetBitmap(w, h, dpi, dpi, PixelFormats.Pbgra32);
        var white = new DrawingVisual();
        using (var dc = white.RenderOpen())
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, PageWidth, PageHeight));
        bmp.Render(white);
        bmp.Render(page.Visual);
        bmp.Freeze();
        return bmp;
    }

    /// <summary>Schreibt alle Seiten als PDF. progress: (Seite, Seitenzahl).</summary>
    public static void Save(DocumentPaginator paginator, string path, string title, Action<int, int> progress = null, double dpi = 200, int quality = 90)
    {
        int count = paginator.PageCount;
        var images = new List<(byte[] Jpeg, int W, int H)>();
        for (int i = 0; i < count; i++)
        {
            progress?.Invoke(i + 1, count);
            var bmp = RenderPage(paginator, i, dpi);
            var rgb = new FormatConvertedBitmap(bmp, PixelFormats.Bgr24, null, 0);
            var enc = new JpegBitmapEncoder { QualityLevel = quality };
            enc.Frames.Add(BitmapFrame.Create(rgb));
            using var ms = new MemoryStream();
            enc.Save(ms);
            images.Add((ms.ToArray(), rgb.PixelWidth, rgb.PixelHeight));
        }
        Write(path, title, images);
    }

    private static void Write(string path, string title, List<(byte[] Jpeg, int W, int H)> pages)
    {
        const double pw = 595.28, ph = 841.89; // A4 in Punkt
        var inv = CultureInfo.InvariantCulture;
        var offsets = new List<long>();
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        void W(string s) { var b = Encoding.ASCII.GetBytes(s); fs.Write(b, 0, b.Length); }
        void Obj() => offsets.Add(fs.Position);

        W("%PDF-1.4\n");
        fs.Write(new byte[] { (byte)'%', 0xE2, 0xE3, 0xCF, 0xD3, (byte)'\n' });
        int n = pages.Count;
        // Objektnummern: 1 Katalog, 2 Seitenbaum, 3 Info, dann je Seite: Seite, Inhalt, Bild
        int First(int i) => 4 + i * 3;

        Obj(); W("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Obj(); W("2 0 obj\n<< /Type /Pages /Kids [" + string.Join(" ", Enumerable.Range(0, n).Select(i => $"{First(i)} 0 R")) + $"] /Count {n} >>\nendobj\n");
        Obj(); W("3 0 obj\n<< /Title " + PdfString(title) + " /Producer (FU Studio Inventar) /CreationDate (D:" + DateTime.Now.ToString("yyyyMMddHHmmss", inv) + ") >>\nendobj\n");

        for (int i = 0; i < n; i++)
        {
            var (jpeg, w, h) = pages[i];
            int pageObj = First(i), contentObj = pageObj + 1, imageObj = pageObj + 2;
            var content = $"q {pw.ToString("0.##", inv)} 0 0 {ph.ToString("0.##", inv)} 0 0 cm /Im0 Do Q\n";

            Obj(); W($"{pageObj} 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {pw.ToString("0.##", inv)} {ph.ToString("0.##", inv)}] " +
                     $"/Resources << /XObject << /Im0 {imageObj} 0 R >> >> /Contents {contentObj} 0 R >>\nendobj\n");
            Obj(); W($"{contentObj} 0 obj\n<< /Length {content.Length} >>\nstream\n{content}endstream\nendobj\n");
            Obj(); W($"{imageObj} 0 obj\n<< /Type /XObject /Subtype /Image /Width {w} /Height {h} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {jpeg.Length} >>\nstream\n");
            fs.Write(jpeg, 0, jpeg.Length);
            W("\nendstream\nendobj\n");
        }

        long xref = fs.Position;
        W($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) W(o.ToString("0000000000", inv) + " 00000 n \n");
        W($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R /Info 3 0 R >>\nstartxref\n{xref}\n%%EOF\n");
    }

    /// <summary>Text als PDF-String (UTF-16BE mit BOM, hexadezimal – Umlaute bleiben erhalten).</summary>
    private static string PdfString(string s)
    {
        var bytes = Encoding.BigEndianUnicode.GetBytes(s ?? "");
        return "<FEFF" + string.Concat(bytes.Select(b => b.ToString("X2"))) + ">";
    }
}
