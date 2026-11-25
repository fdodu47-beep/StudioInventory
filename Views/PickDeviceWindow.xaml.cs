using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FUStudioInventar.Models;

namespace FUStudioInventar.Views;

/// <summary>Einfache Geräteauswahl mit Suchfeld.</summary>
public partial class PickDeviceWindow : Window
{
    private readonly List<Device> _all;
    public Device Selected { get; private set; }

    public PickDeviceWindow(List<Device> devices, string title)
    {
        InitializeComponent();
        _all = devices.OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        TitleText.Text = title;
        List.ItemsSource = _all;
        Loaded += (_, _) => FilterBox.Focus();
    }

    private void Filter_Changed(object sender, TextChangedEventArgs e)
    {
        var q = FilterBox.Text.Trim();
        List.ItemsSource = q.Length == 0 ? _all : _all.Where(d =>
            $"{d.Name} {d.Manufacturer} {d.Category} {d.InventoryId}".Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList();
        if (List.Items.Count == 1) List.SelectedIndex = 0;
    }

    private void List_DoubleClick(object sender, MouseButtonEventArgs e) => Ok_Click(sender, e);

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Selected = List.SelectedItem as Device;
        if (Selected == null) return;
        DialogResult = true;
    }
}
