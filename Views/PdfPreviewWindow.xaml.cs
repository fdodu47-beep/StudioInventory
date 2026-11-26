using System.Printing;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using FUStudioInventar.Helpers;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Vorschau eines Berichts mit direktem PDF-Export (ohne Druckertreiber) und optionalem Drucken.</summary>
public partial class PdfPreviewWindow : Window
{
    private readonly FlowDocument _doc;
    private readonly string _title;
    private readonly DocumentPaginator _paginator;
    private string _savedPath;

    public PdfPreviewWindow(FlowDocument doc, string title)
    {
        InitializeComponent();
        _doc = doc;
        _title = title;
        var wa = SystemParameters.WorkArea;
        Height = Math.Min(Height, wa.Height - 24);
        Width = Math.Min(Width, wa.Width - 24);
        TitleText.Text = "Vorschau – " + title;
        Title = TitleText.Text;

        _paginator = PdfWriter.Paginate(doc);
        Loaded += (_, _) => RenderPreview();
        ZoomText.Text = "90 %";
    }

    private void RenderPreview()
    {
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            int n = _paginator.PageCount;
            PageInfo.Text = n == 1 ? "1 Seite (A4)" : $"{n} Seiten (A4)";
            for (int i = 0; i < n; i++)
            {
                var bmp = PdfWriter.RenderPage(_paginator, i, 120);
                var img = new Image { Source = bmp, Width = PdfWriter.PageWidth, Height = PdfWriter.PageHeight, Stretch = Stretch.Fill };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                Pages.Children.Add(new Border
                {
                    Child = img,
                    Margin = new Thickness(0, 0, 0, 22),
                    Background = Brushes.White,
                    Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 2, Opacity = 0.45, Color = Colors.Black }
                });
            }
        }
        finally { Mouse.OverrideCursor = null; }
    }

    private void Zoom_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (Zoom == null) return;
        Zoom.ScaleX = Zoom.ScaleY = e.NewValue;
        ZoomText.Text = $"{Math.Round(e.NewValue * 100)} %";
    }

    private static string SafeFileName(string s) =>
        Regex.Replace(s ?? "Export", @"[\\/:*?""<>|]+", "-").Trim();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var folder = App.Db.GetMeta("pdf_folder");
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = Loc.T("Als PDF speichern"),
            Filter = Loc.T("PDF-Dokument|*.pdf"),
            FileName = SafeFileName(_title) + "_" + DateTime.Now.ToString("yyyy-MM-dd") + ".pdf",
            InitialDirectory = folder,
            AddExtension = true,
            DefaultExt = ".pdf"
        };
        if (dlg.ShowDialog(this) != true) return;

        SaveButton.IsEnabled = false;
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            PdfWriter.Save(_paginator, dlg.FileName, _title,
                (page, total) => { PageInfo.Text = $"Erzeuge Seite {page} von {total} …"; DoEvents(); });
            App.Db.SetMeta("pdf_folder", Path.GetDirectoryName(dlg.FileName));
            _savedPath = dlg.FileName;
            SavedText.Text = "Gespeichert: " + dlg.FileName;
            SavedBar.Visibility = Visibility.Visible;
        }
        catch (IOException ex)
        {
            Dlg.Show(this, "Die PDF-Datei konnte nicht gespeichert werden:\n\n" + ex.Message +
                            "\n\nIst die Datei vielleicht noch in einem anderen Programm geöffnet?", "PDF speichern",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            Dlg.Show(this, "Beim Erzeugen der PDF-Datei ist ein Fehler aufgetreten:\n\n" + ex.Message, "PDF speichern",
                            MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Mouse.OverrideCursor = null;
            SaveButton.IsEnabled = true;
            int n = _paginator.PageCount;
            PageInfo.Text = n == 1 ? "1 Seite (A4)" : $"{n} Seiten (A4)";
        }
    }

    /// <summary>Lässt die Oberfläche kurz Fortschritt anzeigen.</summary>
    private static void DoEvents() =>
        Application.Current.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => { }));

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new PrintDialog();
        if (dlg.ShowDialog() != true) return;
        dlg.PrintDocument(_paginator, _title);
    }

    private void OpenPdf_Click(object sender, RoutedEventArgs e) => Shell.Open(_savedPath);

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (_savedPath == null) return;
        try { System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{_savedPath}\""); }
        catch { Shell.Open(Path.GetDirectoryName(_savedPath)); }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
