using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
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
    private readonly HashSet<int> _zones = [];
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
        ZonesExpander.IsExpanded = true;
        ZonesPanel.Children.Add(BuildBody());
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

    /// <summary>The human silhouette seen from behind: click where it hurts, click again to remove (same picture as the phone).</summary>
    private UIElement BuildBody()
    {
        const double W = 220, H = 352;
        var panel = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        var canvas = new Canvas { Width = W, Height = H, Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Left };
        var skin = new SolidColorBrush(Color.FromRgb(0xF1, 0xE8, 0xDC));
        var edge = new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x8A));
        Point P(double x, double y) => new(x * W, BodyFigure.PictureY(y) * H);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };

        // arms first, so the shoulders overlap them
        foreach (var right in new[] { false, true })
        {
            double M(double x) => right ? 1 - x : x;
            var sh = P(M(0.235), 0.07); var el = P(M(0.15), 0.27); var wr = P(M(0.11), 0.42);
            foreach (var (a, b, t) in new[] { (sh, el, 0.085 * W), (el, wr, 0.065 * W) })
            {
                canvas.Children.Add(new System.Windows.Shapes.Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = edge, StrokeThickness = t + 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false });
                canvas.Children.Add(new System.Windows.Shapes.Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = skin, StrokeThickness = t, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false });
            }
        }
        var pts = BodyFigure.Outline();
        Point Mid(int i) { var a = pts[i]; var b = pts[(i + 1) % pts.Count]; return P((a.X + b.X) / 2, (a.Y + b.Y) / 2); }
        var fig = new PathFigure { StartPoint = Mid(pts.Count - 1), IsClosed = true };
        for (int i = 0; i < pts.Count; i++)
            fig.Segments.Add(new QuadraticBezierSegment(P(pts[i].X, pts[i].Y), Mid(i), true));
        canvas.Children.Add(new System.Windows.Shapes.Path { Data = new PathGeometry(new[] { fig }), Fill = skin, Stroke = edge, StrokeThickness = 1.5, IsHitTestVisible = false });
        var headR = 0.075 * W;
        canvas.Children.Add(new System.Windows.Shapes.Ellipse { Width = headR * 2, Height = headR * 2, Fill = skin, Stroke = edge, StrokeThickness = 1.5, IsHitTestVisible = false });
        Canvas.SetLeft(canvas.Children[^1], 0.5 * W - headR); Canvas.SetTop(canvas.Children[^1], 0.058 * H - headR);

        var marks = new Dictionary<int, System.Windows.Shapes.Ellipse>();
        foreach (var s in BodyFigure.Spots)
        {
            var e = new System.Windows.Shapes.Ellipse { Width = s.Rx * W * 2, Height = s.Ry * 0.9 * H * 2, Fill = new SolidColorBrush(Color.FromArgb(0x26, 0, 0, 0)), Stroke = edge, StrokeThickness = 1, IsHitTestVisible = false };
            Canvas.SetLeft(e, s.Cx * W - s.Rx * W); Canvas.SetTop(e, BodyFigure.PictureY(s.Cy) * H - s.Ry * 0.9 * H);
            canvas.Children.Add(e);
            marks[s.Id] = e;
        }
        void Refresh()
        {
            foreach (var (id, e) in marks)
            {
                var on = _zones.Contains(id);
                e.Fill = new SolidColorBrush(on ? Color.FromArgb(0xCC, 0xB3, 0x26, 0x1E) : Color.FromArgb(0x26, 0, 0, 0));
                e.Stroke = on ? new SolidColorBrush(Color.FromRgb(0x8C, 0x1D, 0x18)) : edge;
            }
            summary.Text = _zones.Count == 0 ? string.Empty : string.Join(", ", RehabBody.PainZones.Where(z => _zones.Contains(z.Id)).Select(z => z.Label(_lang)));
        }
        canvas.MouseLeftButtonDown += (_, e) =>
        {
            var p = e.GetPosition(canvas);
            if (BodyFigure.HitTest(p.X / W, p.Y / H) is { } id && !_zones.Remove(id)) _zones.Add(id);
            Refresh();
        };
        panel.Children.Add(canvas);
        panel.Children.Add(summary);
        return panel;
    }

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
        var zones = RehabBody.PainZones.Where(z => _zones.Contains(z.Id)).Select(z => z.Id).ToList();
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
