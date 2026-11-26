using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;

namespace FUStudioInventar.Views;

/// <summary>Eine Reihe im Gehäuse.</summary>
public class RackRow
{
    public List<Device> Modules { get; } = new();
    public int UsedHp => Modules.Sum(m => m.Hp is > 0 ? m.Hp.Value : 8);
    public int FreeHp { get; set; }
    public double FreeWidth => FreeHp * EurorackLayout.PxPerHp;
    public Visibility FreeVisibility => FreeHp > 0 ? Visibility.Visible : Visibility.Collapsed;
    public string FreeText => FreeHp >= 4 ? $"frei\n{FreeHp} HP" : "";
}

public class CaseGroup
{
    public string Name { get; set; }
    public List<Device> Modules { get; set; }
    public List<RackRow> Rows { get; set; } = new();
    /// <summary>HP je Reihe laut Gehäuse (0 = unbekannt).</summary>
    public int HpPerRow { get; set; }
    public int RowCount { get; set; }
    public double RackWidth => Math.Max(HpPerRow, Rows.Count == 0 ? 0 : Rows.Max(r => r.UsedHp)) * EurorackLayout.PxPerHp;

    public string Summary
    {
        get
        {
            int hp = Modules.Sum(m => m.Hp ?? 0);
            double value = Modules.Sum(m => m.Price ?? 0);
            var cap = HpPerRow > 0 && RowCount > 0 ? $"{hp} von {HpPerRow * RowCount} HP" : $"{hp} HP";
            return $"{Modules.Count} Module  ·  {cap}  ·  {Fmt.Price(value)}";
        }
    }

    public string Hint
    {
        get
        {
            if (HpPerRow > 0 && RowCount > 0 && Rows.Count > RowCount)
                return $"Hinweis: In der Reihenfolge der Erfassung passen die Module nicht in {RowCount} {(RowCount == 1 ? "Reihe" : "Reihen")} à {HpPerRow} HP – es werden {Rows.Count} Reihen angezeigt.";
            if (HpPerRow == 0 && Name != EurorackLayout.NoCase)
                return "Gehäusebreite unbekannt – angezeigt in Reihen à 84 HP. Tipp: beim Gehäuse unter Technische Daten z. B. „Breite: 2x 140 HP“ eintragen.";
            return "";
        }
    }
    public Visibility HintVisibility => Hint.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
}

/// <summary>Verteilt Module auf die Reihen eines Gehäuses.</summary>
public static class EurorackLayout
{
    public const double PxPerHp = 9.0;
    public const string NoCase = "Ohne Gehäuse";
    private const int DefaultHp = 84;

    /// <summary>Reihen und HP je Reihe: aus den technischen Daten des Gehäuses („2x 140 HP“, „84 HP“), sonst bekannte Modelle.</summary>
    public static (int Rows, int HpPerRow) CaseSize(string caseName, List<Device> all)
    {
        if (string.IsNullOrWhiteSpace(caseName) || caseName == NoCase) return (0, 0);
        var caseDev = all.FirstOrDefault(d => string.Equals(d.Name, caseName, StringComparison.OrdinalIgnoreCase)
                                              && !d.Category.Equals(Catalog.EurorackCategory, StringComparison.OrdinalIgnoreCase));
        if (caseDev != null)
        {
            var specs = App.Db.GetDetails(caseDev.Id)?.Specs ?? new List<SpecEntry>();
            foreach (var sp in specs)
            {
                var text = sp.Key + " " + sp.Value;
                var m = Regex.Match(text, @"(\d+)\s*[x×]\s*(\d+)\s*(HP|TE)", RegexOptions.IgnoreCase);
                if (m.Success) return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
            }
            foreach (var sp in specs)
            {
                var m = Regex.Match(sp.Key + " " + sp.Value, @"(\d{2,3})\s*(HP|TE)\b", RegexOptions.IgnoreCase);
                if (m.Success) return (1, int.Parse(m.Groups[1].Value));
            }
        }
        var n = caseName.ToLowerInvariant();
        if (n.Contains("eurorack go")) return (2, 140);   // Behringer Eurorack Go: 2 Reihen à 140 HP
        if (n.Contains("eurorack rack")) return (1, 84);  // Behringer Eurorack Rack: 19", 84 HP
        return (0, 0);
    }

    /// <summary>Module in Erfassungsreihenfolge auffüllen; passt ein Modul nicht mehr, beginnt die nächste Reihe.</summary>
    public static List<RackRow> Fill(List<Device> modules, int hpPerRow)
    {
        int cap = hpPerRow > 0 ? hpPerRow : DefaultHp;
        var rows = new List<RackRow>();
        var cur = new RackRow();
        foreach (var m in modules)
        {
            int hp = m.Hp is > 0 ? m.Hp.Value : 8;
            if (cur.Modules.Count > 0 && cur.UsedHp + hp > cap)
            {
                rows.Add(cur);
                cur = new RackRow();
            }
            cur.Modules.Add(m);
        }
        if (cur.Modules.Count > 0) rows.Add(cur);
        foreach (var r in rows) r.FreeHp = Math.Max(0, cap - r.UsedHp);
        return rows;
    }
}

public partial class EurorackView : UserControl
{
    public EurorackView()
    {
        InitializeComponent();
        Load();
    }

    private void Load()
    {
        Stats.Update(App.Db.GetStats(), 3);
        var all = App.Db.GetDevices();
        var modules = all
            .Where(d => d.Category == Catalog.EurorackCategory && !d.IsWishlist && d.Status != Catalog.StatusSold)
            .ToList();

        var groups = modules
            .GroupBy(m => string.IsNullOrWhiteSpace(m.CaseName) ? EurorackLayout.NoCase : m.CaseName)
            .OrderBy(g => g.Key == EurorackLayout.NoCase ? 1 : 0).ThenBy(g => g.Key)
            .Select(g =>
            {
                var list = g.OrderBy(m => m.CreatedAt).ToList();
                var (rows, hp) = EurorackLayout.CaseSize(g.Key, all);
                return new CaseGroup { Name = g.Key, Modules = list, HpPerRow = hp, RowCount = rows, Rows = EurorackLayout.Fill(list, hp) };
            })
            .ToList();

        Groups.ItemsSource = groups;
        EmptyHint.Visibility = groups.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Module_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is Device d) MainWindow.Instance.OpenDevice(d.Id);
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        var w = new EditDeviceWindow(null, Catalog.StatusInventory, Catalog.EurorackCategory) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() != true) return;
        if (w.StartLookup && w.SavedId > 0) MainWindow.Instance.OpenDevice(w.SavedId, true);
        else Load();
    }
}
