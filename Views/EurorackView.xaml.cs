using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;

namespace FUStudioInventar.Views;

public class CaseGroup
{
    public string Name { get; set; }
    public List<Device> Modules { get; set; }
    public string Summary
    {
        get
        {
            int hp = Modules.Sum(m => m.Hp ?? 0);
            double value = Modules.Sum(m => m.Price ?? 0);
            return $"{Modules.Count} Module  ·  {hp} HP  ·  {Fmt.Price(value)}";
        }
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
        var modules = App.Db.GetDevices()
            .Where(d => d.Category == Catalog.EurorackCategory && !d.IsWishlist && d.Status != Catalog.StatusSold)
            .ToList();

        var groups = modules
            .GroupBy(m => string.IsNullOrWhiteSpace(m.CaseName) ? "Ohne Gehäuse" : m.CaseName)
            .OrderBy(g => g.Key == "Ohne Gehäuse" ? 1 : 0).ThenBy(g => g.Key)
            .Select(g => new CaseGroup { Name = g.Key, Modules = g.OrderBy(m => m.CreatedAt).ToList() })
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
