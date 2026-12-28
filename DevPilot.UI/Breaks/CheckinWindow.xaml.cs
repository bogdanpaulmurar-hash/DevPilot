using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DevPilot.Core.Breaks;
using DevPilot.Core.Rehab;

namespace DevPilot.UI.Breaks;

/// <summary>
/// The morning / evening check-in of the rehab profile: pain 0–10, how you feel, medicines yes/no (steps in the evening).
/// Shown in the corner without taking the focus; "Later" brings it back after the repeat time.
/// </summary>
public partial class CheckinWindow : Window
{
    private readonly string _lang;
    private readonly bool _evening;
    private readonly Action<CheckinAnswer> _onSend;
    private readonly Action<int> _onLater;
    private int _snoozeMinutes;
    private int? _pain;
    private string _feeling = string.Empty;
    private bool? _meds;
    private bool _answered;
    private string _place = "birou";
    private string _notify = "devpilot";
    private readonly List<CheckBox> _medBoxes = [];
    private readonly List<(PainZone Zone, CheckBox Box)> _zoneBoxes = [];
    private int? _numbness;
    private string? _numbSide;
    private readonly bool _medList;
    private string? _sitDuration;
    private string? _sitOnset;

    public CheckinWindow(string language, bool evening, Action<CheckinAnswer> onSend, Action<int> onLater, IReadOnlyList<string>? medicines = null, bool askSitting = false)
    {
        InitializeComponent();
        _lang = language;
        _evening = evening;
        _onSend = onSend;
        _onLater = onLater;
        TitleText.Text = T(evening ? "ciEvening" : "ciMorning");
        PainLabel.Text = T("ciPain");
        FeelLabel.Text = T("ciFeel");
        MedsLabel.Text = T("ciMeds");
        NoteLabel.Text = T("ciNote");
        StepsLabel.Text = T("ciSteps");
        StepsLabel.Visibility = StepsBox.Visibility = evening ? Visibility.Visible : Visibility.Collapsed;
        SendButton.Content = T("ciSend");
        SnoozeLabel.Text = T("ciSnooze");

        var painButtons = new List<ToggleButton>();
        for (int i = 0; i <= 10; i++)
        {
            int value = i;
            var b = Chip(i.ToString(), 34);
            b.Click += (_, _) => { _pain = value; Only(painButtons, b); };
            painButtons.Add(b);
            PainPanel.Children.Add(b);
        }
        var feelButtons = new List<ToggleButton>();
        foreach (var (key, stored) in new[] { ("ciGood", "Bine"), ("ciSoSo", "Așa și așa"), ("ciBad", "Rău") })
        {
            var b = Chip(T(key), 0);
            var value = stored;
            b.Click += (_, _) => { _feeling = value; Only(feelButtons, b); };
            feelButtons.Add(b);
            FeelPanel.Children.Add(b);
        }
        _medList = medicines is { Count: > 0 };
        if (_medList)
        {
            MedsLabel.Text = T("ciMedsPick");
            MedsPanel.Visibility = Visibility.Collapsed;
            MedsList.Visibility = Visibility.Visible;
            foreach (var name in medicines!)
            {
                var box = new CheckBox { Content = name, Margin = new Thickness(0, 0, 0, 3) };
                _medBoxes.Add(box);
                MedsList.Children.Add(box);
            }
        }
        ZonesExpander.Header = T("ciZones");
        ZonesExpander.Visibility = Visibility.Visible;
        foreach (var zone in RehabBody.PainZones)
        {
            var box = new CheckBox { Content = zone.Label(_lang), Margin = new Thickness(0, 0, 14, 3) };
            _zoneBoxes.Add((zone, box));
            ZonesPanel.Children.Add(box);
        }
        NumbLabel.Text = T("ciNumb");
        var numbButtons = new List<ToggleButton>();
        for (int i = 1; i <= 10; i++)
        {
            int value = i;
            var b = Chip(i.ToString(), 34);
            b.Click += (_, _) =>
            {
                if (_numbness == value) { _numbness = null; b.IsChecked = false; } else { _numbness = value; Only(numbButtons, b); }
            };
            numbButtons.Add(b);
            NumbPanel.Children.Add(b);
        }
        var sideButtons = new List<ToggleButton>();
        foreach (var (key, value) in new[] { ("ciLeft", RehabBody.Left), ("ciRight", RehabBody.Right) })
        {
            var b = Chip(T(key), 0);
            var v = value;
            b.Click += (_, _) => { _numbSide = v; Only(sideButtons, b); };
            sideButtons.Add(b);
            NumbSidePanel.Children.Add(b);
        }
        var medButtons = new List<ToggleButton>();
        foreach (var (key, value) in new[] { ("ciYes", true), ("ciNo", false) })
        {
            var b = Chip(T(key), 0);
            var v = value;
            b.Click += (_, _) => { _meds = v; Only(medButtons, b); };
            medButtons.Add(b);
            MedsPanel.Children.Add(b);
        }

        if (askSitting)
        {
            SitLabel.Text = T("ciSit"); SitOnsetLabel.Text = T("ciSitOnset");
            SitLabel.Visibility = SitPanel.Visibility = SitOnsetLabel.Visibility = SitOnsetPanel.Visibility = Visibility.Visible;
            var durButtons = new List<ToggleButton>();
            foreach (var d in new[] { "sub 1 h", "1-2 h", "2-4 h", "4-6 h", "peste 6 h" })
            {
                var b = Chip(d, 0); var v = d;
                b.Click += (_, _) => { _sitDuration = v; Only(durButtons, b); };
                durButtons.Add(b); SitPanel.Children.Add(b);
            }
            var onsetButtons = new List<ToggleButton>();
            foreach (var (key, stored) in new[] { ("ciSitNone", "nu a aparut"), ("ciSit1", "sub 1 h"), ("ciSit12", "1-2 h"), ("ciSit24", "2-4 h"), ("ciSit4", "peste 4 h") })
            {
                var b = Chip(T(key), 0); var v = stored;
                b.Click += (_, _) => { _sitOnset = v; Only(onsetButtons, b); };
                onsetButtons.Add(b); SitOnsetPanel.Children.Add(b);
            }
        }

        if (!evening)
        {
            PlaceLabel.Text = T("ciPlace"); NotifyLabel.Text = T("ciNotify");
            PlaceLabel.Visibility = PlacePanel.Visibility = Visibility.Visible;
            NotifyLabel.Visibility = NotifyPanel.Visibility = Visibility.Visible;
            var placeButtons = new List<ToggleButton>();
            var notifyButtons = new List<ToggleButton>();
            foreach (var (key, value) in new[] { ("ciOffice", "birou"), ("ciHomeWork", "munca_acasa"), ("ciHome", "acasa") })
            {
                var b = Chip(T(key), 0);
                var v = value;
                b.IsChecked = v == _place;
                b.Click += (_, _) =>
                {
                    _place = v; Only(placeButtons, b);
                    NotifyLabel.Visibility = NotifyPanel.Visibility = DayMode.IsWorkPlace(v) ? Visibility.Visible : Visibility.Collapsed;
                };
                placeButtons.Add(b);
                PlacePanel.Children.Add(b);
            }
            foreach (var (key, value) in new[] { ("ciLaptop", "devpilot"), ("ciPhone", "telefon") })
            {
                var b = Chip(T(key), 0);
                var v = value;
                b.IsChecked = v == _notify;
                b.Click += (_, _) => { _notify = v; Only(notifyButtons, b); };
                notifyButtons.Add(b);
                NotifyPanel.Children.Add(b);
            }
        }

        SendButton.Click += (_, _) => Send();
        foreach (var minutes in RehabCheckins.SnoozeMinutes)
        {
            var m = minutes;
            var b = new Button { Content = BreakText.Get(_lang, "plusMin", m), Margin = new Thickness(0, 0, 6, 6), MinWidth = 64 };
            b.Click += (_, _) => { _snoozeMinutes = m; Close(); };
            SnoozePanel.Children.Add(b);
        }
        Closed += (_, _) => { if (!_answered) _onLater(_snoozeMinutes); };
        MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 16);
        SizeChanged += (_, _) => Place();
        Loaded += (_, _) => Place();
    }

    public DevPilot.Models.NoticeCorner Corner { get; set; } = DevPilot.Models.NoticeCorner.TopLeft;

    private string T(string key) => BreakText.Get(_lang, key);

    private static ToggleButton Chip(string text, double width)
    {
        var b = new ToggleButton { Content = text, Margin = new Thickness(0, 0, 6, 6), Width = width > 0 ? width : 96 };
        if (Application.Current?.TryFindResource("DayToggle") is Style style) b.Style = style;
        return b;
    }

    private static void Only(IEnumerable<ToggleButton> all, ToggleButton on)
    {
        foreach (var b in all) b.IsChecked = ReferenceEquals(b, on);
    }

    private void Send()
    {
        if (_pain is null)
        {
            ErrorText.Text = T("ciPickPain");
            ErrorText.Visibility = Visibility.Visible;
            return;
        }
        _answered = true;
        var zones = _zoneBoxes.Where(z => z.Box.IsChecked == true).Select(z => z.Zone.Id).ToList();
        var taken = _medList ? _medBoxes.Where(b => b.IsChecked == true).Select(b => (string)b.Content).ToList() : null;
        var answer = new CheckinAnswer(_pain.Value, _feeling, _medList ? null : _meds, _evening ? StepsBox.Text : string.Empty, NoteBox.Text, _evening ? null : _place, _evening ? null : _notify,
            taken, zones, _numbness, _numbness is null ? null : _numbSide, _sitDuration, _sitOnset);
        Close();
        _onSend(answer);
    }

    private void Place()
    {
        var a = SystemParameters.WorkArea;
        (Left, Top) = NoticePlacement.Place(Corner, a.Left, a.Top, a.Right, a.Bottom, ActualWidth, ActualHeight, 8);
    }
}
