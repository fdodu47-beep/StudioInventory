using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>
/// Datumsfeld: freie Eingabe (z. B. „15.04.2025“, „04.2025“, „2025“) plus Kalender-Auswahl über das Symbol rechts.
/// Verhält sich im Code wie eine TextBox (Text, Focus).
/// </summary>
public partial class DateField : UserControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(DateField),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) =>
        {
            var f = (DateField)d;
            var v = e.NewValue as string ?? "";
            if (f.Box.Text != v) f.Box.Text = v;
        }));

    public string Text
    {
        get => (string)GetValue(TextProperty) ?? "";
        set => SetValue(TextProperty, value ?? "");
    }

    private bool _picking;

    public DateField()
    {
        InitializeComponent();
        Box.TextChanged += (_, _) => { if (Text != Box.Text) Text = Box.Text; };
        Cal.Language = XmlLanguage.GetLanguage(Fmt.Region.StartsWith(Loc.Current) ? Fmt.Region : Loc.DefaultRegion(Loc.Current));
        TodayButton.Content = Loc.T("Heute");
        ClearButton.Content = Loc.T("Leeren");
    }

    public new bool Focus() => Box.Focus();

    /// <summary>Gesetztes Datum lesen: „15.04.2025“, „04.2025“ (→ 1.4.) oder „2025“ (→ 1.1.).</summary>
    private static DateTime? Parse(string s)
    {
        s = (s ?? "").Trim();
        // gleiche Regeln wie beim Speichern (Region: 15.04.2025, 15/04/2025 bzw. 04/15/2025)
        return Fmt.TryParseFlexDate(s, out var stored) ? Fmt.FlexDateStart(stored) : null;
    }

    private void Pick_Checked(object sender, RoutedEventArgs e)
    {
        _picking = true;
        var d = Parse(Box.Text);
        Cal.SelectedDate = d;
        Cal.DisplayDate = d ?? DateTime.Today;
        _picking = false;
    }

    private void Cal_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_picking || Cal.SelectedDate is not DateTime d) return;
        Box.Text = Fmt.Date(d);
        PickButton.IsChecked = false;
        Mouse.Capture(null);   // Kalender hält sonst die Maus fest (nächster Klick ginge verloren)
        Box.Focus();
        Box.CaretIndex = Box.Text.Length;
    }

    private void Today_Click(object sender, RoutedEventArgs e)
    {
        Box.Text = Fmt.Date(DateTime.Today);
        PickButton.IsChecked = false;
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        Box.Text = "";
        PickButton.IsChecked = false;
    }
}
