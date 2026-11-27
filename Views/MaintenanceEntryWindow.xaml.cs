using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;

using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public partial class MaintenanceEntryWindow : Window
{
    private readonly MaintenanceEntry _entry;
    private readonly bool _isNew;

    public MaintenanceEntryWindow(Device device, MaintenanceEntry entry = null, string suggestedKind = null)
    {
        InitializeComponent();
        _isNew = entry == null;
        _entry = entry ?? new MaintenanceEntry { DeviceId = device.Id, Date = DateTime.Today.ToString("yyyy-MM-dd"), Kind = suggestedKind ?? MaintenanceKinds.Strings };

        TitleText.Text = _isNew ? "Wartung eintragen" : "Wartungseintrag bearbeiten";
        DeviceText.Text = $"{device.Name}  ·  {device.InventoryId}";
        KindBox.ItemsSource = MaintenanceKinds.All;
        KindBox.Text = _entry.Kind;
        DateBox.Text = Fmt.FlexDate(_entry.Date);
        DetailsBox.Text = _entry.Details;
        CostBox.Text = _entry.Cost.HasValue ? _entry.Cost.Value.ToString("0.00", Fmt.UI) : "";
        DeleteButton.Visibility = _isNew ? Visibility.Collapsed : Visibility.Visible;

        if (_isNew && string.IsNullOrEmpty(_entry.Details)) SuggestDetails(device);
        Loaded += (_, _) => DetailsBox.Focus();
    }

    /// <summary>Beim Saitenwechsel die Saiten vom letzten Mal vorschlagen.</summary>
    private void SuggestDetails(Device device)
    {
        var last = App.Db.GetMaintenance(device.Id).FirstOrDefault(m => m.Kind == KindBox.Text && m.HasDetails);
        if (last != null) DetailsBox.Text = last.Details;
    }

    private void Kind_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_isNew || !IsLoaded || KindBox.SelectedItem is not string kind) return;
        var last = App.Db.GetMaintenance(_entry.DeviceId).FirstOrDefault(m => m.Kind == kind && m.HasDetails);
        DetailsBox.Text = last?.Details ?? "";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!Fmt.TryParseFlexDate(DateBox.Text, out var date) || date.Length == 0)
        { ErrorText.Text = "Bitte ein gültiges Datum eingeben (z. B. 24.11.2026)."; DateBox.Focus(); return; }
        var kind = (KindBox.Text ?? "").Trim();
        if (kind.Length == 0) { ErrorText.Text = "Bitte die Art der Wartung angeben."; KindBox.Focus(); return; }
        double? cost = null;
        if (!string.IsNullOrWhiteSpace(CostBox.Text))
        {
            if (!Fmt.TryParsePrice(CostBox.Text, out var c)) { ErrorText.Text = "Kosten bitte als Zahl eingeben (z. B. 12,90)."; CostBox.Focus(); return; }
            cost = c;
        }

        _entry.Date = date;
        _entry.Kind = kind;
        _entry.Details = DetailsBox.Text.Trim();
        _entry.Cost = cost;
        App.Db.SaveMaintenance(_entry);
        DialogResult = true;
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Dlg.Show($"Wartungseintrag „{_entry.Kind}“ vom {_entry.DateText} löschen?", "Löschen",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        App.Db.DeleteMaintenance(_entry);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
