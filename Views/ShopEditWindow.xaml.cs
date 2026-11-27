using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Shop anlegen/bearbeiten – mit Abruf-Test an einem Beispiel-Produktlink.</summary>
public partial class ShopEditWindow : Window
{
    private readonly Shop _shop;
    private readonly bool _isNew;
    private bool _nameTouched, _domainTouched;
    private string _testedUrl;
    private bool? _testOk;
    private string _testSummary = "";

    public Shop Result { get; private set; }

    public ShopEditWindow(Shop shop = null, bool runTest = false)
    {
        InitializeComponent();
        _isNew = shop == null;
        _shop = shop ?? new Shop { Favorite = true };
        TitleText.Text = _isNew ? "Shop hinzufügen" : _shop.Name;
        NameBox.Text = _shop.Name;
        DomainBox.Text = _shop.Domain;
        SearchBox.Text = _shop.SearchUrl;
        FavoriteBox.IsChecked = _shop.Favorite;
        TestUrlBox.Text = _shop.TestUrl;
        _nameTouched = !_isNew;
        _domainTouched = !_isNew;
        NameBox.TextChanged += (_, _) => { if (NameBox.IsKeyboardFocused) _nameTouched = true; };
        DomainBox.TextChanged += (_, _) => { if (DomainBox.IsKeyboardFocused) _domainTouched = true; };
        if (_shop.TestOk.HasValue) ShowStored();
        Loaded += (_, _) =>
        {
            if (_isNew)
            {
                // Produktlink aus der Zwischenablage vorschlagen
                try
                {
                    var t = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : "";
                    if (Shops.IsWebUrl(t)) TestUrlBox.Text = t;
                }
                catch { }
                TestUrlBox.Focus();
            }
            if (runTest) Test_Click(this, new RoutedEventArgs());
        };
    }

    private void ShowStored()
    {
        SetResult(_shop.TestOk == true, _shop.TestOk == true ? "Abruf erfolgreich" : "Abruf nicht möglich",
            (_shop.TestSummary ?? "") + (string.IsNullOrEmpty(_shop.TestedAt) ? "" : "\n" + Loc.F("Getestet am {0}", _shop.TestedAt)));
    }

    private void TestUrl_Changed(object sender, TextChangedEventArgs e)
    {
        var host = Shops.Host(TestUrlBox.Text);
        if (host == null) return;
        if (!_nameTouched || string.IsNullOrWhiteSpace(NameBox.Text)) NameBox.Text = Shops.GuessName(host);
        if (!_domainTouched || string.IsNullOrWhiteSpace(DomainBox.Text)) DomainBox.Text = Shops.BareDomain(host);
    }

    private void SetResult(bool ok, string title, string details)
    {
        TestIcon.Text = ok ? "" : "";
        TestIcon.Foreground = (Brush)FindResource(ok ? "SuccessBrush" : "DangerBrush");
        TestTitle.Text = title;
        TestDetails.Text = details;
    }

    private async Task<bool> RunTest()
    {
        var url = TestUrlBox.Text.Trim();
        if (!Shops.IsWebUrl(url))
        {
            ErrorText.Text = "Bitte den Link zu einer Produktseite einfügen.";
            TestUrlBox.Focus();
            return false;
        }
        ErrorText.Text = "";
        TestButton.IsEnabled = SaveButton.IsEnabled = false;
        TestIcon.Text = "";
        TestIcon.Foreground = (Brush)FindResource("TextMutedBrush");
        TestTitle.Text = "Teste Abruf …";
        TestDetails.Text = url;
        TestImageBorder.Visibility = Visibility.Collapsed;
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            var p = await ShopImport.FetchAsync(url, cts.Token);
            var lines = new List<string>();
            if (p.FromPage)
            {
                lines.Add(Loc.F("Name: {0}", p.Name));
                lines.Add(Loc.F("Hersteller: {0}", string.IsNullOrWhiteSpace(p.Manufacturer) ? "–" : p.Manufacturer));
                lines.Add(Loc.F("Preis: {0}", p.Price.HasValue ? Helpers.Fmt.Price(p.Price) : "–"));
                lines.Add(Loc.F("Kategorie: {0}", string.IsNullOrWhiteSpace(p.Category) ? "–" : p.Category));
                lines.Add(Loc.F("Beschreibung: {0}", string.IsNullOrWhiteSpace(p.Description) && p.Features.Count == 0 ? "–" : Loc.T("ja")));
                lines.Add(Loc.F("Technische Daten: {0}", p.Specs.Count));
                lines.Add(Loc.F("Produktfotos: {0}", p.ImageUrls.Count));
                var img = p.ImageUrls.Count > 0 ? await OnlineLookup.DownloadImageAsync(p.ImageUrls[0], cts.Token) : null;
                if (img != null) { TestImage.Source = img.Preview; TestImageBorder.Visibility = Visibility.Visible; }
            }
            else
            {
                lines.Add(string.IsNullOrWhiteSpace(p.Problem) ? Loc.T("Die Seite enthielt keine lesbaren Produktdaten.") : Loc.T(p.Problem));
                if (!string.IsNullOrWhiteSpace(p.Name)) lines.Add(Loc.F("Aus dem Link abgeleitet: {0}", p.Name));
            }
            _testOk = p.FromPage && !string.IsNullOrWhiteSpace(p.Name);
            _testSummary = string.Join("\n", lines);
            _testedUrl = url;
            SetResult(_testOk == true, _testOk == true ? "Abruf erfolgreich" : "Abruf nicht möglich", _testSummary);
            return _testOk == true;
        }
        catch (Exception ex)
        {
            _testOk = false;
            _testSummary = ex.Message;
            _testedUrl = url;
            SetResult(false, "Abruf nicht möglich", ex.Message);
            return false;
        }
        finally
        {
            TestButton.IsEnabled = SaveButton.IsEnabled = true;
        }
    }

    private async void Test_Click(object sender, RoutedEventArgs e) => await RunTest();

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0) { ErrorText.Text = "Bitte einen Namen eingeben."; NameBox.Focus(); return; }
        var domain = DomainBox.Text.Trim();
        if (domain.Length == 0) domain = Shops.BareDomain(Shops.Host(TestUrlBox.Text) ?? "");
        if (domain.Length == 0) { ErrorText.Text = "Bitte die Domain eingeben (z. B. musicstore.de)."; DomainBox.Focus(); return; }
        var search = SearchBox.Text.Trim();
        if (search.Length > 0 && !search.Contains("{q}")) { ErrorText.Text = "Die Suchadresse braucht den Platzhalter {q}."; SearchBox.Focus(); return; }

        // Test (erneut), wenn der Link neu ist oder noch nicht getestet wurde
        if (!string.Equals(_testedUrl, TestUrlBox.Text.Trim(), StringComparison.Ordinal) || _testOk == null)
        {
            if (TestUrlBox.Text.Trim().Length == 0) { ErrorText.Text = "Bitte einen Produktlink für den Test eingeben."; TestUrlBox.Focus(); return; }
            await RunTest();
        }
        if (_testOk != true)
        {
            var r = Dlg.Show(this, "Der Abruf der Produktdaten hat nicht geklappt. Den Shop trotzdem speichern?\n\nLinks dieses Shops werden dann übernommen, aber evtl. nur Name und Hersteller aus dem Link abgeleitet.",
                "Shop", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            if (r != MessageBoxResult.Yes) return;
        }

        _shop.Name = name;
        _shop.Domain = domain;
        _shop.SearchUrl = search;
        _shop.Favorite = FavoriteBox.IsChecked == true;
        _shop.TestUrl = TestUrlBox.Text.Trim();
        _shop.TestOk = _testOk;
        _shop.TestSummary = _testSummary;
        _shop.TestedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        Result = _shop;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
