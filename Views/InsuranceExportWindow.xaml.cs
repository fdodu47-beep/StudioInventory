using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public partial class InsuranceExportWindow : Window
{
    private static readonly string[] OwnedStatuses = { "Im Inventar", "Verliehen", "In Reparatur" };
    private readonly List<Device> _all;
    private bool _ready;

    public InsuranceExportWindow()
    {
        InitializeComponent();
        var wa = SystemParameters.WorkArea;
        Height = Math.Min(Height, wa.Height - 24);

        _all = App.Db.GetDevices().Where(d => !d.IsWishlist && d.Status != Catalog.StatusSold).ToList();

        OwnerBox.Text = App.Db.GetMeta("insurance_owner") ?? "";
        PolicyBox.Text = App.Db.GetMeta("insurance_policy") ?? "";

        foreach (var st in _all.Select(d => d.Status).Distinct().OrderBy(StatusOrder))
            StatusPanel.Children.Add(Check(st, true));
        foreach (var cat in _all.GroupBy(d => Cat(d)).OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
            CategoryPanel.Children.Add(Check(cat.Key, true, $"{cat.Key} ({cat.Count()})"));

        _ready = true;
        UpdateSummary();
    }

    private static int StatusOrder(string status)
    {
        int i = Array.IndexOf(OwnedStatuses, status);
        return i < 0 ? 99 : i;
    }

    public List<Device> Result { get; private set; }
    public PdfExporter.InsuranceOptions Options { get; private set; }

    private static string Cat(Device d) => string.IsNullOrWhiteSpace(d.Category) ? "Ohne Kategorie" : d.Category;

    private CheckBox Check(string tag, bool isChecked, string label = null)
    {
        var cb = new CheckBox { Content = label ?? tag, Tag = tag, IsChecked = isChecked, Margin = new Thickness(0, 0, 22, 8) };
        cb.Checked += (_, _) => UpdateSummary();
        cb.Unchecked += (_, _) => UpdateSummary();
        return cb;
    }

    private static HashSet<string> Selected(Panel p) =>
        p.Children.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToHashSet();

    private List<Device> Selection()
    {
        var st = Selected(StatusPanel);
        var cats = Selected(CategoryPanel);
        return _all.Where(d => st.Contains(d.Status) && cats.Contains(Cat(d))).ToList();
    }

    private void UpdateSummary()
    {
        if (!_ready) return;
        var list = Selection();
        SummaryText.Text = $"{list.Count} Geräte  ·  Kaufpreis {Fmt.Price(list.Sum(d => d.Price ?? 0))}";
        CreateButton.IsEnabled = list.Count > 0;
    }

    private void SetAllCats(bool value)
    {
        foreach (var cb in CategoryPanel.Children.OfType<CheckBox>()) cb.IsChecked = value;
    }

    private void AllCats_Click(object sender, RoutedEventArgs e) => SetAllCats(true);
    private void NoCats_Click(object sender, RoutedEventArgs e) => SetAllCats(false);

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        App.Db.SetMeta("insurance_owner", OwnerBox.Text.Trim());
        App.Db.SetMeta("insurance_policy", PolicyBox.Text.Trim());
        var options = new PdfExporter.InsuranceOptions
        {
            Owner = OwnerBox.Text.Trim(),
            Policy = PolicyBox.Text.Trim(),
            Photos = PhotosBox.IsChecked == true,
            GroupByCategory = GroupBox.IsChecked == true,
            MarkMissing = HintsBox.IsChecked == true,
        };
        Result = Selection();
        Options = options;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
