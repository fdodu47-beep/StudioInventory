using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Eingebaute Hilfe (ab 1.26.0): Inhaltsverzeichnis, Suche, Text in der gewählten Sprache, PDF-Handbuch.</summary>
public partial class HelpView : UserControl
{
    private readonly string _title;
    private readonly string _intro;
    private readonly List<HelpSection> _sections;
    private string _current;

    public HelpView(string section = null)
    {
        InitializeComponent();
        // Hilfetexte liegen bereits in der gewählten Sprache vor – nicht noch einmal übersetzen
        Loc.SetSkip(Toc, true);
        Loc.SetSkip(Viewer, true);
        (_title, _intro, _sections) = HelpContent.Parse(HelpContent.Markdown());
        _current = section ?? _sections.FirstOrDefault()?.Id;
        Render();
    }

    /// <summary>Abschnitt anzeigen (z. B. wenn F1 im offenen Hilfe-Fenster erneut gedrückt wird).</summary>
    public void ShowSection(string section)
    {
        if (string.IsNullOrEmpty(section) || !_sections.Any(s => s.Id == section)) return;
        _current = section;
        SearchBox.Text = "";
        Render();
    }

    /// <summary>Im eigenen Fenster: Abstände ohne die Titelleiste des Hauptfensters.</summary>
    public void UseWindowLayout()
    {
        if (Content is Grid g) g.Margin = new Thickness(30, 14, 30, 24);
    }

    private HelpContent.Style ScreenStyle() => new()
    {
        Text = (Brush)FindResource("TextBrush"),
        Muted = (Brush)FindResource("TextMutedBrush"),
        Accent = (Brush)FindResource("AccentSoftBrush"),
        Font = (FontFamily)FindResource("UiFont"),
        Size = 14.5
    };

    private List<HelpSection> Visible()
    {
        var q = (SearchBox.Text ?? "").Trim();
        return q.Length == 0 ? _sections : _sections.Where(s => s.PlainText.Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList();
    }

    private void Render()
    {
        var list = Visible();
        bool searching = (SearchBox.Text ?? "").Trim().Length > 0;
        Toc.Children.Clear();
        foreach (var s in list)
        {
            var b = new Button
            {
                Style = (Style)FindResource("RowButton"), Content = new TextBlock { Text = s.Title, TextWrapping = TextWrapping.Wrap, FontSize = 14 },
                Padding = new Thickness(12, 9, 8, 9), HorizontalContentAlignment = HorizontalAlignment.Left
            };
            if (s.Id == _current && !searching)
            {
                b.Background = (Brush)FindResource("SelectedCardBrush");
                b.FontWeight = FontWeights.SemiBold;
            }
            var id = s.Id;
            b.Click += (_, _) => { _current = id; SearchBox.Text = ""; Render(); };
            Toc.Children.Add(b);
        }

        var st = ScreenStyle();
        var doc = new FlowDocument
        {
            FontFamily = st.Font, FontSize = st.Size, Foreground = st.Text, Background = Brushes.Transparent,
            PagePadding = new Thickness(22, 16, 22, 24), ColumnWidth = double.PositiveInfinity, TextAlignment = TextAlignment.Left
        };
        // ohne Suche: nur der gewählte Abschnitt (Einleitung beim ersten); mit Suche: alle Treffer
        var show = searching ? list : list.Where(s => s.Id == _current).ToList();
        if (!searching && _sections.FirstOrDefault()?.Id == _current && _intro.Length > 0)
        {
            doc.Blocks.Add(new Paragraph(new Run(_title)) { FontSize = st.Size * 1.9, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
            HelpContent.AddLines(doc, _intro.Split('\n'), st);
        }
        if (show.Count == 0)
            doc.Blocks.Add(new Paragraph(new Run(Loc.T("Nichts gefunden."))) { Foreground = st.Muted });
        HelpContent.AddSections(doc, show, st);
        Viewer.Document = doc;
    }

    private void Search_Changed(object sender, TextChangedEventArgs e) => Render();

    private void Pdf_Click(object sender, RoutedEventArgs e) => Services.PdfExporter.ExportManual();
}
