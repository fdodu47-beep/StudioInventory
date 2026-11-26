using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Helpers;
using FUStudioInventar.Models;

using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

public partial class DocumentsView : UserControl
{
    private readonly List<DeviceDocument> _docs;
    private readonly List<FirmwareEntry> _fw;

    public DocumentsView()
    {
        InitializeComponent();
        _docs = App.Db.GetAllDocuments();
        _fw = App.Db.GetAllFirmware();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var q = (SearchBox.Text ?? "").Trim();
        bool Match(string s) => q.Length == 0 || (s ?? "").Contains(q, StringComparison.OrdinalIgnoreCase);

        var docs = _docs.Where(d => Match(d.Title) || Match(d.DeviceName) || Match(d.DocType) || Match(d.Language)).ToList();
        var fw = _fw.Where(f => Match(f.DeviceName) || Match(f.Component) || Match(f.Version) || Match(f.State))
                    .OrderBy(f => f.State == "Update verfügbar" ? 0 : 1).ThenBy(f => f.DeviceName).ToList();

        DocsList.ItemsSource = docs;
        FwList.ItemsSource = fw;
        DocsTitle.Text = $"Dokumente ({docs.Count})";
        FwTitle.Text = $"Firmware & Software ({fw.Count})";
        DocsEmpty.Visibility = docs.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        FwEmpty.Visibility = fw.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        int updates = _fw.Count(f => f.State == "Update verfügbar");
        FwUpdates.Text = updates > 0 ? $"{updates} Update(s) verfügbar" : "";
    }

    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        if (DocsList != null) ApplyFilter();
    }

    private void OpenDoc_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not DeviceDocument d) return;
        if (!d.Exists) { Dlg.Show("Die Datei wurde nicht gefunden:\n" + d.Path, "Dokument", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        Shell.Open(d.Path);
    }

    private void ShowDoc_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is DeviceDocument d) Shell.ShowInExplorer(d.Path);
    }

    private void OpenDevice_Click(object sender, RoutedEventArgs e)
    {
        var ctx = (sender as FrameworkElement)?.DataContext;
        long id = ctx switch
        {
            DeviceDocument d => d.DeviceId,
            FirmwareEntry f => f.DeviceId,
            _ => 0
        };
        if (id > 0) MainWindow.Instance.OpenDevice(id);
    }
}
