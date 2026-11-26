using System.Globalization;
using System.Windows;
using FUStudioInventar.Models;

using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public partial class SoldWindow : Window
{
    private readonly Device _d;

    public SoldWindow(Device d)
    {
        InitializeComponent();
        _d = d;
        NameText.Text = d.Name;
        PriceBox.Text = d.AskingPrice.HasValue ? d.AskingPrice.Value.ToString("N2", Fmt.De) : "";
        DateBox.Text = DateTime.Today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        Loaded += (_, _) => { PriceBox.Focus(); PriceBox.SelectAll(); };
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        double? price = null;
        var t = PriceBox.Text.Replace("€", "").Trim();
        if (t.Length > 0)
        {
            if (!double.TryParse(t, NumberStyles.Number, Fmt.De, out var p) || p < 0)
            {
                Dlg.Show(this, "Bitte einen gültigen Preis eingeben.", "Verkauft", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            price = p;
        }
        string date = "";
        if (DateBox.Text.Trim().Length > 0 && !Fmt.TryParseFlexDate(DateBox.Text.Trim(), out date))
        {
            Dlg.Show(this, "Bitte ein Datum wie 25.11.2026 eingeben.", "Verkauft", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        App.Db.MarkSold(_d.Id, price, date);
        DialogResult = true;
    }
}
