using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Verleih (ab 1.36.0): Gerät verleihen, Rückgabe vermerken, Verleih bearbeiten.</summary>
public static class LoanDialog
{
    private static TextBlock Label(string text, bool first = false) =>
        new() { Text = Loc.T(text), FontSize = 14, Margin = new Thickness(0, first ? 0 : 14, 0, 8) };

    private static string Today => DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Gerät verleihen. true, wenn gespeichert.</summary>
    public static bool Lend(Window owner, Device d) => Form(owner, d, null);

    /// <summary>Angaben eines (offenen oder abgeschlossenen) Verleihs ändern.</summary>
    public static bool Edit(Window owner, Device d, Loan loan) => Form(owner, d, loan);

    private static bool Form(Window owner, Device d, Loan loan)
    {
        var body = new StackPanel();
        var person = new ComboBox { IsEditable = true, Height = 42, FontSize = 15, ItemsSource = App.Db.GetBorrowers(), Text = loan?.Person ?? "" };
        Loc.SetSkip(person, true);
        var contact = new TextBox { Text = loan?.Contact ?? "", Height = 42, FontSize = 15 };
        Loc.SetSkip(contact, true);
        var since = new DateField { Text = Fmt.FlexDate(loan?.Since ?? Today) };
        var due = new DateField { Text = Fmt.FlexDate(loan?.Due ?? "") };
        var notes = new TextBox { Text = loan?.Notes ?? "", Height = 42, FontSize = 15 };
        Loc.SetSkip(notes, true);
        DateField returned = null;
        TextBox returnNote = null;
        var error = new TextBlock { Foreground = Brushes2.Warning, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };

        body.Children.Add(Label("An wen", true));
        body.Children.Add(person);
        body.Children.Add(Label("Kontakt (Telefon, E-Mail – optional)"));
        body.Children.Add(contact);
        var dates = new Grid();
        dates.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        dates.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        dates.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var c1 = new StackPanel(); c1.Children.Add(Label("Verliehen am")); c1.Children.Add(since);
        var c2 = new StackPanel(); c2.Children.Add(Label("Rückgabe bis (optional)")); c2.Children.Add(due);
        Grid.SetColumn(c2, 2);
        dates.Children.Add(c1); dates.Children.Add(c2);
        body.Children.Add(dates);
        body.Children.Add(Label("Notiz (z. B. Zubehör, Zustand)"));
        body.Children.Add(notes);
        if (loan != null && !loan.IsOpen)
        {
            returned = new DateField { Text = Fmt.FlexDate(loan.Returned) };
            returnNote = new TextBox { Text = loan.ReturnNote, Height = 42, FontSize = 15 };
            Loc.SetSkip(returnNote, true);
            body.Children.Add(Label("Zurückgegeben am"));
            body.Children.Add(returned);
            body.Children.Add(Label("Rückgabe-Vermerk"));
            body.Children.Add(returnNote);
        }
        body.Children.Add(error);

        string sinceS = "", dueS = "", retS = "";
        bool Validate()
        {
            error.Text = "";
            if (person.Text.Trim().Length == 0) { error.Text = Loc.T("Bitte angeben, an wen das Gerät verliehen ist."); return false; }
            if (!Fmt.TryParseFlexDate(since.Text, out sinceS) || string.IsNullOrEmpty(sinceS)) { error.Text = Loc.T("Bitte ein gültiges Datum für „Verliehen am“ angeben."); return false; }
            dueS = "";
            if (due.Text.Trim().Length > 0 && !Fmt.TryParseFlexDate(due.Text, out dueS)) { error.Text = Loc.T("Bitte ein gültiges Datum für „Rückgabe bis“ angeben."); return false; }
            if (returned != null && (!Fmt.TryParseFlexDate(returned.Text, out retS) || string.IsNullOrEmpty(retS))) { error.Text = Loc.T("Bitte ein gültiges Rückgabedatum angeben."); return false; }
            return true;
        }

        var title = loan == null ? Loc.F("„{0}“ verleihen", d.Name) : Loc.T("Verleih bearbeiten");
        if (!TextPrompt.ShowForm(owner, title, body, Validate, person)) return false;

        var l = loan ?? new Loan { DeviceId = d.Id };
        l.Person = person.Text.Trim();
        l.Contact = contact.Text.Trim();
        l.Since = sinceS;
        l.Due = dueS ?? "";
        l.Notes = notes.Text.Trim();
        if (returned != null) { l.Returned = retS; l.ReturnNote = returnNote.Text.Trim(); }
        if (loan == null)
        {
            App.Db.StartLoan(l);
            Toast.Show(Loc.F("„{0}“ ist an {1} verliehen.", d.Name, l.Person), Loc.T("Verleih"), Toast.Kind.Success, translate: false);
        }
        else App.Db.UpdateLoan(l);
        return true;
    }

    /// <summary>Rückgabe vermerken (Datum, Vermerk) – stellt den vorherigen Status wieder her.</summary>
    public static bool Return(Window owner, Device d, Loan loan)
    {
        var body = new StackPanel();
        var info = new TextBlock
        {
            Text = Loc.F("Verliehen an {0} seit {1}.", loan.Person, Fmt.FlexDate(loan.Since)), FontSize = 14, TextWrapping = TextWrapping.Wrap,
            Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("TextMutedBrush")
        };
        Loc.SetSkip(info, true);
        var when = new DateField { Text = Fmt.FlexDate(Today) };
        var note = new TextBox { Height = 42, FontSize = 15 };
        Loc.SetSkip(note, true);
        var error = new TextBlock { Foreground = Brushes2.Warning, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
        body.Children.Add(info);
        body.Children.Add(Label("Zurückgegeben am"));
        body.Children.Add(when);
        body.Children.Add(Label("Rückgabe-Vermerk (optional, z. B. „alles in Ordnung“ oder „Kratzer am Gehäuse“)"));
        body.Children.Add(note);
        body.Children.Add(error);
        string ret = "";
        bool Validate()
        {
            error.Text = "";
            if (!Fmt.TryParseFlexDate(when.Text, out ret) || string.IsNullOrEmpty(ret)) { error.Text = Loc.T("Bitte ein gültiges Rückgabedatum angeben."); return false; }
            return true;
        }
        if (!TextPrompt.ShowForm(owner, Loc.F("„{0}“ zurückgenommen", d.Name), body, Validate, note)) return false;
        App.Db.ReturnLoan(loan.Id, ret, note.Text.Trim());
        Toast.Show(Loc.F("Rückgabe von „{0}“ vermerkt.", d.Name), Loc.T("Verleih"), Toast.Kind.Success, translate: false);
        return true;
    }
}
