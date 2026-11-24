using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public partial class MaintenanceRemindersWindow : Window
{
    private readonly Device _device;
    private readonly bool _stringInstrument;
    private readonly int _general;
    private readonly Dictionary<string, TextBox> _boxes = new();

    public MaintenanceRemindersWindow(Device device, List<MaintenanceReminder> reminders)
    {
        InitializeComponent();
        _device = device;
        _stringInstrument = MaintenanceKinds.IsStringInstrument(device);
        _general = MaintenanceService.StringsDefaultMonths;
        DeviceText.Text = device.Name;

        foreach (var kind in MaintenanceKinds.Remindable)
        {
            var own = reminders.FirstOrDefault(r => r.Kind == kind);
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            var label = new TextBlock { Text = kind, FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
            var box = new TextBox { Height = 36, HorizontalContentAlignment = HorizontalAlignment.Right };
            var unit = new TextBlock { Text = "Monate", Foreground = Brushes2.Grey, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };

            if (own != null) box.Text = own.IntervalMonths.ToString();
            if (kind == MaintenanceKinds.Strings && _stringInstrument && _general > 0)
                box.Tag = $"Standard {_general}";

            Grid.SetColumn(box, 1);
            Grid.SetColumn(unit, 2);
            grid.Children.Add(label);
            grid.Children.Add(box);
            grid.Children.Add(unit);
            Rows.Children.Add(grid);
            _boxes[kind] = box;
        }

        GeneralHint.Text = _stringInstrument
            ? (_general > 0
                ? $"Für Saiteninstrumente gilt beim Saitenwechsel automatisch alle {_general} Monate (Einstellungen). Leer lassen = Standard, 0 = keine Erinnerung für dieses Instrument."
                : "Die allgemeine Saitenwechsel-Erinnerung ist in den Einstellungen ausgeschaltet.")
            : "";
        GeneralHint.Visibility = _stringInstrument ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var values = new Dictionary<string, int?>();
        foreach (var (kind, box) in _boxes)
        {
            var t = box.Text.Trim();
            if (t.Length == 0) { values[kind] = null; continue; }
            if (!int.TryParse(t, out var n) || n < 0 || n > 240)
            {
                ErrorText.Text = $"„{kind}“: bitte eine Zahl von 0 bis 240 eingeben.";
                box.Focus();
                return;
            }
            // 0 ist nur beim Saitenwechsel von Saiteninstrumenten sinnvoll (schaltet den Standard ab)
            values[kind] = n == 0 && !(kind == MaintenanceKinds.Strings && _stringInstrument) ? null : n;
        }
        foreach (var (kind, months) in values) App.Db.SetReminder(_device.Id, kind, months);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
