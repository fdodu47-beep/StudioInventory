using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Gerätedetails → Verleih (ab 1.36.0): aktueller Verleih, Rückgabe, Verlauf.</summary>
public partial class DeviceDetailView
{
    private List<Loan> _loans = new();

    private void RenderLoans()
    {
        var dev = _det.Device;
        _loans = App.Db.GetLoans(dev.Id);
        var open = dev.IsLent ? _loans.FirstOrDefault(l => l.IsOpen) : null;
        bool canLend = !dev.IsWishlist && dev.Status != Catalog.StatusSold;
        LendButton.Visibility = canLend || dev.IsLent ? Visibility.Visible : Visibility.Collapsed;
        LendButton.Content = Loc.T(dev.IsLent ? "Zurücknehmen" : "Verleihen");
        LendButton.Tag = dev.IsLent ? "" : "";

        JumpLoan.Visibility = dev.IsLent || _loans.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        LoanPanel.Children.Clear();
        Brush R(string k) => (Brush)FindResource(k);

        if (dev.IsLent)
        {
            var head = new TextBlock { FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            head.Text = open != null ? Loc.F("Verliehen an {0}", open.Person) : Loc.T("Verliehen (ohne Angaben)");
            Loc.SetSkip(head, true);
            LoanPanel.Children.Add(head);
            if (open != null)
            {
                var lines = new List<string> { Loc.F("seit {0}", Fmt.FlexDate(open.Since)) };
                if (!string.IsNullOrEmpty(open.Due)) lines.Add(Loc.F(open.Overdue ? "Rückgabe überfällig ({0})" : "zurück bis {0}", Fmt.FlexDate(open.Due)));
                if (!string.IsNullOrEmpty(open.Contact)) lines.Add(open.Contact);
                var sub = new TextBlock { Text = string.Join("  ·  ", lines), FontSize = 13.5, Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap,
                    Foreground = open.Overdue ? Brushes2.Danger : R("TextMutedBrush") };
                Loc.SetSkip(sub, true);
                LoanPanel.Children.Add(sub);
                if (!string.IsNullOrEmpty(open.Notes))
                {
                    var n = new TextBlock { Text = open.Notes, FontSize = 13.5, Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap };
                    Loc.SetSkip(n, true);
                    LoanPanel.Children.Add(n);
                }
            }
            var btns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 4) };
            var back = new Button { Style = (Style)FindResource("SecondaryButton"), Tag = "", Content = Loc.T("Zurückgenommen …") };
            back.Click += (_, _) => Lend_Click(back, new RoutedEventArgs());
            btns.Children.Add(back);
            if (open != null)
            {
                var edit = new Button { Style = (Style)FindResource("IconButton"), Content = "\uE70F", ToolTip = Loc.T("Verleih bearbeiten"), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                edit.Click += (_, _) => { if (LoanDialog.Edit(Window.GetWindow(this), dev, open)) Reload(); };
                btns.Children.Add(edit);
            }
            LoanPanel.Children.Add(btns);
        }

        var history = _loans.Where(l => !l.IsOpen).ToList();
        if (history.Count == 0) return;
        LoanPanel.Children.Add(new TextBlock { Text = Loc.T("Verlauf"), Style = (Style)FindResource("FactLabel"), Margin = new Thickness(0, dev.IsLent ? 12 : 0, 0, 4) });
        foreach (var l in history)
        {
            var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var t = new TextBlock { FontSize = 13.5, TextWrapping = TextWrapping.Wrap,
                Text = $"{l.Person}  ·  {Fmt.FlexDate(l.Since)} – {Fmt.FlexDate(l.Returned)}" + (string.IsNullOrEmpty(l.ReturnNote) ? "" : "  ·  " + l.ReturnNote) };
            Loc.SetSkip(t, true);
            row.Children.Add(t);
            var edit = new Button { Style = (Style)FindResource("IconButton"), Content = "\uE70F", ToolTip = Loc.T("Verleih bearbeiten"), VerticalAlignment = VerticalAlignment.Top };
            var loan = l;
            edit.Click += (_, _) => { if (LoanDialog.Edit(Window.GetWindow(this), dev, loan)) Reload(); };
            Grid.SetColumn(edit, 1);
            row.Children.Add(edit);
            LoanPanel.Children.Add(row);
        }
    }

    private void Lend_Click(object sender, RoutedEventArgs e)
    {
        if (_det == null) return;
        SaveNotesIfDirty();
        var dev = _det.Device;
        var owner = Window.GetWindow(this);
        if (dev.IsLent)
        {
            var open = App.Db.GetLoans(dev.Id, openOnly: true).FirstOrDefault();
            if (open != null) { if (!LoanDialog.Return(owner, dev, open)) return; }
            else
            {
                // Status „Verliehen“ ohne Verleih-Eintrag (z. B. von Hand gesetzt): nur den Status zurücksetzen
                if (Dlg.Show(owner, Loc.F("„{0}“ wieder auf „Im Inventar“ setzen?", dev.Name), "Verleih", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                App.Db.SetDevicesStatus(new[] { dev.Id }, Catalog.StatusInventory);
            }
        }
        else if (!LoanDialog.Lend(owner, dev)) return;
        Reload();
    }
}
