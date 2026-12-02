using System.Windows;
using System.Windows.Controls;
using FUStudioInventar.Models;
using FUStudioInventar.Services;

namespace FUStudioInventar.Views;

/// <summary>Rack &amp; Strom im Geräte-Editor (ab 1.30.0): Platz im 19"-Rack und Steckdose einer Steckdosenleiste.</summary>
public partial class EditDeviceWindow
{
    private sealed record IdChoice(long? Id, string Text)
    {
        public override string ToString() => Text;
    }

    private List<Rack> _racks = new();
    private List<PowerStrip> _strips = new();
    private List<Device> _allDevices = new();
    private ComboBox _rackBox, _stripBox, _socketBox;
    private TextBox _unitBox, _heightBox;
    private ComboBox _powerCableBox;
    private List<IdChoice> _powerChoices = new();

    /// <summary>Netzkabel aus dem Kabelbestand (ab 1.33.0).</summary>
    private void AddPowerCableRow()
    {
        List<CableType> types;
        try { types = App.Db.GetCableTypes(); } catch { return; }
        var power = new[] { Plugs.Schuko, Plugs.Iec, Plugs.Euro, Plugs.Dc };
        _powerChoices = new List<IdChoice> { new(null, Loc.T("kein Netzkabel (z. B. Steckernetzteil)")) };
        _powerChoices.AddRange(types.OrderBy(t => power.Contains(t.PlugA) || power.Contains(t.PlugB) ? 0 : 1).ThenBy(t => t.Title).Select(t => new IdChoice(t.Id, t.Title)));
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
        row.Children.Add(new TextBlock { Text = Loc.T("Netzkabel"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
        _powerCableBox = new ComboBox { Width = 340, Height = 36, ItemsSource = _powerChoices,
            SelectedItem = _powerChoices.FirstOrDefault(c => c.Id == _existing?.Device.PowerCableTypeId) ?? _powerChoices[0] };
        Loc.SetSkip(_powerCableBox, true);
        row.Children.Add(_powerCableBox);
        if (types.Count == 0)
            row.Children.Add(new TextBlock { Text = Loc.T("Kabeltypen legst du auf der Seite „Kabel“ an."), Style = (Style)FindResource("Muted"), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) });
        RackPanel.Children.Add(row);
    }

    private void BuildRack()
    {
        RackPanel.Children.Clear();
        try
        {
            _racks = App.Db.GetRacks();
            _strips = App.Db.GetPowerStrips();
            _allDevices = App.Db.GetDevices();
        }
        catch { return; }
        var d = _existing?.Device;

        if (_racks.Count == 0 && _strips.Count == 0)
        {
            RackPanel.Children.Add(new TextBlock
            {
                Text = Loc.T("Noch keine Racks oder Steckdosenleisten angelegt. Das geht im Studio-Plan unter „Racks & Strom“."),
                Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap, FontSize = 13
            });
            AddPowerCableRow();
            return;
        }

        var g = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        foreach (var w in new[] { 1.4, 0.12, 0.55, 0.12, 0.55, 0.3, 1.4, 0.12, 0.8 })
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w, GridUnitType.Star) });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        void Label(string text, int col)
        {
            var t = new TextBlock { Text = Loc.T(text), Style = (Style)FindResource("FieldLabel") };
            Grid.SetColumn(t, col);
            g.Children.Add(t);
        }
        Label("19\"-Rack", 0);
        Label("ab HE (oben = 1)", 2);
        Label("Höhe (HE)", 4);
        Label("Steckdosenleiste", 6);
        Label("Steckdose", 8);

        var racks = new List<IdChoice> { new(null, "–") };
        racks.AddRange(_racks.Select(r => new IdChoice(r.Id, r.ToString())));
        _rackBox = new ComboBox { Height = 36, ItemsSource = racks, SelectedItem = racks.FirstOrDefault(r => r.Id == d?.Rack19Id) ?? racks[0] };
        Loc.SetSkip(_rackBox, true);
        _unitBox = new TextBox { Height = 36, Text = d?.Rack19Unit?.ToString() ?? "" };
        bool rackDevice = (d?.ModuleType ?? ModuleTypeBox.SelectedItem as string ?? "").Contains("19");
        _heightBox = new TextBox { Height = 36, Text = (d?.Rack19Height ?? 1).ToString() };
        var strips = new List<IdChoice> { new(null, "–") };
        strips.AddRange(_strips.Select(s => new IdChoice(s.Id, s.Name + (s.RackId is long rid && _racks.FirstOrDefault(r => r.Id == rid) is { } rk ? "  ·  " + rk.Name : ""))));
        _stripBox = new ComboBox { Height = 36, ItemsSource = strips, SelectedItem = strips.FirstOrDefault(s => s.Id == d?.PowerStripId) ?? strips[0] };
        Loc.SetSkip(_stripBox, true);
        _socketBox = new ComboBox { Height = 36 };
        Loc.SetSkip(_socketBox, true);

        void FillSockets()
        {
            var sid = (_stripBox.SelectedItem as IdChoice)?.Id;
            var strip = _strips.FirstOrDefault(s => s.Id == sid);
            var list = new List<IdChoice>();
            if (strip != null)
                for (int i = 1; i <= strip.Sockets; i++)
                {
                    var occ = _allDevices.FirstOrDefault(x => x.PowerStripId == strip.Id && x.PowerSocket == i && x.Id != OwnId);
                    list.Add(new IdChoice(i, occ == null ? i.ToString() : $"{i}  ·  {Loc.F("belegt: {0}", occ.Name)}"));
                }
            _socketBox.ItemsSource = list;
            int? cur = d != null && d.PowerStripId == sid ? d.PowerSocket : null;
            _socketBox.SelectedItem = list.FirstOrDefault(c => c.Id == cur)
                                      ?? (strip == null ? null : list.FirstOrDefault(c => !c.Text.Contains("  ·  ")));
        }
        _stripBox.SelectionChanged += (_, _) => FillSockets();
        FillSockets();
        _rackBox.SelectionChanged += (_, _) =>
        {
            if ((_rackBox.SelectedItem as IdChoice)?.Id is long rid && _unitBox.Text.Trim().Length == 0)
                _unitBox.Text = FirstFreeUnit(rid, ParseHeight()).ToString();
        };

        foreach (var (el, col) in new (FrameworkElement, int)[] { (_rackBox, 0), (_unitBox, 2), (_heightBox, 4), (_stripBox, 6), (_socketBox, 8) })
        {
            Grid.SetRow(el, 1);
            Grid.SetColumn(el, col);
            g.Children.Add(el);
        }
        RackPanel.Children.Add(g);
        if (!rackDevice && d?.Rack19Id == null)
            RackPanel.Children.Add(new TextBlock { Text = Loc.T("Auch Tischgeräte auf einem Fachboden lassen sich einem Rack zuordnen (Höhe = belegte HE)."),
                Style = (Style)FindResource("Muted"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        AddPowerCableRow();
    }

    private int ParseHeight() => int.TryParse(_heightBox?.Text.Trim(), out var h) && h > 0 ? h : 1;

    /// <summary>Oberste freie Höheneinheit für die angegebene Höhe (1, wenn nichts frei ist).</summary>
    private int FirstFreeUnit(long rackId, int height)
    {
        var rack = _racks.FirstOrDefault(r => r.Id == rackId);
        if (rack == null) return 1;
        for (int u = 1; u + height - 1 <= rack.Units; u++)
            if (Occupant(rackId, u, height) == null) return u;
        return 1;
    }

    /// <summary>Was die HE u … u+h−1 im Rack schon belegt (Gerät oder Leiste), sonst null.</summary>
    private string Occupant(long rackId, int u, int h)
    {
        foreach (var x in _allDevices.Where(x => x.Rack19Id == rackId && x.Rack19Unit is int && x.Id != OwnId))
        {
            int a = x.Rack19Unit.Value, b = a + Math.Max(1, x.Rack19Height) - 1;
            if (u <= b && u + h - 1 >= a) return x.Name;
        }
        foreach (var s in _strips.Where(s => s.RackId == rackId && s.RackUnit is int))
            if (s.RackUnit >= u && s.RackUnit <= u + h - 1) return s.Name;
        return null;
    }

    private bool ConfirmRack()
    {
        if (_rackBox == null || (_rackBox.SelectedItem as IdChoice)?.Id is not long rid) return true;
        var rack = _racks.First(r => r.Id == rid);
        int h = ParseHeight();
        if (!int.TryParse(_unitBox.Text.Trim(), out var u) || u < 1 || u + h - 1 > rack.Units)
        {
            ErrorText.Text = Loc.F("Rack „{0}“ hat {1} HE – Position und Höhe passen nicht hinein.", rack.Name, rack.Units);
            _unitBox.Focus();
            return false;
        }
        var occ = Occupant(rid, u, h);
        if (occ == null) return true;
        return Dlg.Show(this, Loc.F("An dieser Stelle im Rack sitzt schon „{0}“. Trotzdem so eintragen?", occ), "Rack & Strom",
                   MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;
    }

    private void SaveRack(long id)
    {
        try
        {
            if (_powerCableBox != null)
            {
                var pc = (_powerCableBox.SelectedItem as IdChoice)?.Id;
                if (pc != _existing?.Device.PowerCableTypeId) App.Db.SetPowerCable(id, pc);
            }
        }
        catch { }
        if (_rackBox == null) return;
        try
        {
            var rid = (_rackBox.SelectedItem as IdChoice)?.Id;
            int.TryParse(_unitBox.Text.Trim(), out var u);
            App.Db.SetRackPlace(id, rid, rid == null ? null : u, ParseHeight());
            var sid = (_stripBox.SelectedItem as IdChoice)?.Id;
            var socket = (int?)(_socketBox.SelectedItem as IdChoice)?.Id;
            App.Db.SetPower(id, sid, sid == null ? null : socket);
        }
        catch (Exception ex)
        {
            Dlg.Show(this, Loc.F("Rack und Strom konnten nicht gespeichert werden:\n{0}", ex.Message), "Rack & Strom", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
