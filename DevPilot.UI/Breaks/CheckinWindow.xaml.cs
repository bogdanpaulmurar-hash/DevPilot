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
    private readonly HashSet<int> _numbZones = [];
    private int? _numbness;
    private string? _numbSide;
    private readonly bool _medList;
    private string? _sitDuration;
    private string? _sitOnset;
    private string? _sitPosition;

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
        for (int i = 0; i <= 10; i++)
        {
            int value = i;
            var b = Chip(i.ToString(), 34);
            b.Click += (_, _) =>
            {
                if (_numbness == value) { _numbness = null; b.IsChecked = false; } else { _numbness = value; Only(numbButtons, b); }
                if (value == 0) { _numbZones.Clear(); if (_numbSide is { } sd) { NumbFootHost.Children.Clear(); NumbFootHost.Children.Add(BuildFoot(sd == RehabBody.Left)); } }
            };
            numbButtons.Add(b);
            NumbPanel.Children.Add(b);
        }
        var sideButtons = new List<ToggleButton>();
        foreach (var (key, value) in new[] { ("ciLeft", RehabBody.Left), ("ciRight", RehabBody.Right) })
        {
            var b = Chip(T(key), 0);
            var v = value;
            b.Click += (_, _) =>
            {
                if (_numbSide != v) _numbZones.Clear();
                _numbSide = v; Only(sideButtons, b);
                NumbFootHost.Children.Clear(); NumbFootHost.Children.Add(BuildFoot(v == RehabBody.Left));
            };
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
            SitPosLabel.Text = T("ciSitPos"); SitLabel.Text = T("ciSit"); SitOnsetLabel.Text = T("ciSitOnset");
            SitPosLabel.Visibility = SitPosPanel.Visibility = Visibility.Visible;
            SitLabel.Visibility = SitPanel.Visibility = SitOnsetLabel.Visibility = SitOnsetPanel.Visibility = Visibility.Visible;
            var posButtons = new List<ToggleButton>();
            foreach (var (key, stored) in new[] { ("ciPosChair", "scaun"), ("ciPosLying", "intins (covor / pat)"), ("ciPosOther", "altfel") })
            {
                var b = Chip(T(key), 0); var v = stored;
                b.Click += (_, _) => { _sitPosition = v; Only(posButtons, b); };
                posButtons.Add(b); SitPosPanel.Children.Add(b);
            }
            var durButtons = new List<ToggleButton>();
            foreach (var d in new[] { "deloc", "sub 1 h", "1-2 h", "2-4 h", "4-6 h", "peste 6 h" })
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

    private static readonly SolidColorBrush Edge = new(Color.FromRgb(0x9C, 0x8B, 0x7A));
    private static LinearGradientBrush Skin(bool diagonal)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = diagonal ? new Point(1, 1) : new Point(1, 0) };
        if (diagonal)
        {
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xF8, 0xEF, 0xE3), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xE2, 0xCD, 0xB5), 1));
        }
        else
        {
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xD9, 0xC3, 0xAA), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xF7, 0xED, 0xE0), 0.35));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xF7, 0xED, 0xE0), 0.65));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(0xD9, 0xC3, 0xAA), 1));
        }
        return brush;
    }

    private static Geometry Smooth(IReadOnlyList<Point> pts, bool closed)
    {
        var fig = new PathFigure { IsClosed = closed };
        if (closed)
        {
            Point Mid(int i) { var a = pts[i]; var b = pts[(i + 1) % pts.Count]; return new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2); }
            fig.StartPoint = Mid(pts.Count - 1);
            for (int i = 0; i < pts.Count; i++) fig.Segments.Add(new QuadraticBezierSegment(pts[i], Mid(i), true));
        }
        else
        {
            fig.StartPoint = pts[0];
            for (int i = 1; i < pts.Count - 1; i++) fig.Segments.Add(new QuadraticBezierSegment(pts[i], new Point((pts[i].X + pts[i + 1].X) / 2, (pts[i].Y + pts[i + 1].Y) / 2), true));
            fig.Segments.Add(new LineSegment(pts[^1], true));
        }
        return new PathGeometry(new[] { fig });
    }

    private static System.Windows.Shapes.Ellipse Zone(double x, double y, double rx, double ry)
    {
        var e = new System.Windows.Shapes.Ellipse { Width = rx * 2, Height = ry * 2, IsHitTestVisible = false };
        Canvas.SetLeft(e, x - rx); Canvas.SetTop(e, y - ry);
        return e;
    }

    private static void Paint(System.Windows.Shapes.Ellipse e, bool on)
    {
        if (on)
        {
            e.Fill = new RadialGradientBrush(Color.FromArgb(0xCC, 0xD4, 0x3A, 0x2F), Color.FromArgb(0x88, 0xB3, 0x26, 0x1E));
            e.Stroke = new SolidColorBrush(Color.FromRgb(0x8C, 0x1D, 0x18)); e.StrokeThickness = 1.5;
        }
        else { e.Fill = Brushes.Transparent; e.Stroke = new SolidColorBrush(Color.FromArgb(0x26, 0, 0, 0)); e.StrokeThickness = 1; }
    }

    /// <summary>The human figure seen from behind: click where it hurts, click again to remove (same picture as the phone).</summary>
    private UIElement BuildBody()
    {
        const double W = 220, H = 352;
        var panel = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        var canvas = new Canvas { Width = W, Height = H, Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Left };
        var light = new SolidColorBrush(Color.FromRgb(0xF7, 0xED, 0xE0));
        Point P(double x, double y) => new(x * W, BodyFigure.PictureY(y) * H);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };

        foreach (var right in new[] { false, true }) // arms first, so the shoulders overlap them
        {
            double M(double x) => right ? 1 - x : x;
            var sh = P(M(0.235), 0.07); var el = P(M(0.15), 0.27); var wr = P(M(0.11), 0.42);
            foreach (var (a, b, t) in new[] { (sh, el, 0.085 * W), (el, wr, 0.065 * W) })
                foreach (var (brush, th) in new[] { ((Brush)Edge, t + 3), (light, t) })
                    canvas.Children.Add(new System.Windows.Shapes.Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = brush, StrokeThickness = th, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false });
            foreach (var (brush, r) in new[] { ((Brush)Edge, 0.04 * W + 1.5), (light, 0.04 * W) })
            {
                var hand = new System.Windows.Shapes.Ellipse { Width = r * 2, Height = r * 2, Fill = brush, IsHitTestVisible = false };
                Canvas.SetLeft(hand, wr.X - r); Canvas.SetTop(hand, wr.Y - r); canvas.Children.Add(hand);
            }
        }
        var outline = Smooth(BodyFigure.Outline().Select(p => P(p.X, p.Y)).ToList(), true);
        canvas.Children.Add(new System.Windows.Shapes.Path { Data = outline, Fill = Skin(false), Stroke = Edge, StrokeThickness = 1.5, IsHitTestVisible = false });

        // head from behind: hair and ears
        var headR = 0.075 * W; var hc = new Point(0.5 * W, 0.058 * H);
        foreach (var sgn in new[] { -1.0, 1.0 })
        {
            var ear = new System.Windows.Shapes.Ellipse { Width = 0.04 * W, Height = 0.04 * W, Fill = light, Stroke = Edge, StrokeThickness = 1, IsHitTestVisible = false };
            Canvas.SetLeft(ear, hc.X + sgn * headR - 0.02 * W); Canvas.SetTop(ear, hc.Y + 0.01 * H - 0.02 * W); canvas.Children.Add(ear);
        }
        var head = new System.Windows.Shapes.Ellipse { Width = headR * 2, Height = headR * 2, Fill = new SolidColorBrush(Color.FromRgb(0x5B, 0x46, 0x36)), Stroke = Edge, StrokeThickness = 1.5, IsHitTestVisible = false };
        Canvas.SetLeft(head, hc.X - headR); Canvas.SetTop(head, hc.Y - headR); canvas.Children.Add(head);

        // anatomy hints and zones, clipped to the body so they read as regions of it
        var layer = new Canvas { Width = W, Height = H, Clip = outline, IsHitTestVisible = false };
        var soft = new SolidColorBrush(Color.FromArgb(0x30, 0, 0, 0));
        foreach (var curve in BodyFigure.Detail)
            foreach (var right in new[] { false, true })
                layer.Children.Add(new System.Windows.Shapes.Path { Data = Smooth(curve.Select(p => P(right ? 1 - p.X : p.X, p.Y)).ToList(), false), Stroke = soft, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
        layer.Children.Add(new System.Windows.Shapes.Line { X1 = P(0.5, 0).X, Y1 = P(0.5, 0).Y, X2 = P(0.5, 0.455).X, Y2 = P(0.5, 0.455).Y, Stroke = soft, StrokeThickness = 2 });
        var marks = new Dictionary<int, System.Windows.Shapes.Ellipse>();
        foreach (var s in BodyFigure.Spots)
        {
            var c = P(s.Cx, s.Cy);
            var e = Zone(c.X, c.Y, s.Rx * W, s.Ry * 0.9 * H);
            Paint(e, false); layer.Children.Add(e); marks[s.Id] = e;
        }
        canvas.Children.Add(layer);
        void Refresh()
        {
            foreach (var (id, e) in marks) Paint(e, _zones.Contains(id));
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

    /// <summary>The foot from below, the side and above for the chosen side: click the numb zones (same pictures and numbering as the phone).</summary>
    private UIElement BuildFoot(bool left)
    {
        const double W = 118, H = 150;
        var host = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        var row = new WrapPanel();
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        var marks = new Dictionary<int, (System.Windows.Shapes.Ellipse E, TextBlock T)>();
        void Refresh()
        {
            foreach (var (id, m) in marks) { Paint(m.E, _numbZones.Contains(id)); m.T.Foreground = _numbZones.Contains(id) ? Brushes.White : new SolidColorBrush(Color.FromArgb(0x99, 0x44, 0x44, 0x44)); }
            summary.Text = _numbZones.Count == 0 ? string.Empty : string.Join(", ", FootFigure.Spots.Where(s => _numbZones.Contains(s.Id)).Select(s => $"{s.Id} {(string.Equals(_lang, "ro", StringComparison.OrdinalIgnoreCase) ? s.Name : s.English)}"));
        }
        foreach (var (panel, title) in new[] { (0, T("ciFootSole")), (1, T("ciFootSide")), (2, T("ciFootTop")) })
        {
            var col = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            col.Children.Add(new TextBlock { Text = title, FontSize = 11, Opacity = 0.7 });
            var canvas = new Canvas { Width = W, Height = H, Background = Brushes.Transparent };
            var (start, pieces) = FootFigure.Outline(panel, left);
            Point Pt((double X, double Y) p) => new(p.X * W, p.Y * H);
            var fig = new PathFigure { StartPoint = Pt(start), IsClosed = true };
            foreach (var b in pieces) fig.Segments.Add(new BezierSegment(Pt(b.C1), Pt(b.C2), Pt(b.End), true));
            var shape = new PathGeometry(new[] { fig });
            canvas.Children.Add(new System.Windows.Shapes.Path { Data = shape, Fill = Skin(true), Stroke = Edge, StrokeThickness = 1.5, IsHitTestVisible = false });
            var layer = new Canvas { Width = W, Height = H, Clip = shape, IsHitTestVisible = false };
            foreach (var s in FootFigure.Spots.Where(s => s.Panel == panel))
            {
                var c = FootFigure.Centre(s, left);
                var e = Zone(c.X * W, c.Y * H, s.Rx * W, s.Ry * H);
                Paint(e, false); layer.Children.Add(e);
                var t = new TextBlock { Text = s.Id.ToString(), FontSize = 9, FontWeight = FontWeights.Bold, IsHitTestVisible = false };
                Canvas.SetLeft(t, c.X * W - 5); Canvas.SetTop(t, c.Y * H - 7); layer.Children.Add(t);
                marks[s.Id] = (e, t);
            }
            canvas.Children.Add(layer);
            var pn = panel;
            canvas.MouseLeftButtonDown += (_, ev) =>
            {
                var p = ev.GetPosition(canvas);
                if (FootFigure.HitTest(pn, left, p.X / W, p.Y / H) is { } id && !_numbZones.Remove(id)) _numbZones.Add(id);
                Refresh();
            };
            col.Children.Add(canvas);
            row.Children.Add(col);
        }
        host.Children.Add(row);
        host.Children.Add(summary);
        Refresh();
        return host;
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
            taken, zones, _numbness, _numbness is null ? null : _numbSide, _sitDuration, _sitOnset, _numbZones.ToList(), _sitPosition);
        Close();
        _onSend(answer);
    }

    private void Place()
    {
        var a = SystemParameters.WorkArea;
        (Left, Top) = NoticePlacement.Place(Corner, a.Left, a.Top, a.Right, a.Bottom, ActualWidth, ActualHeight, 8);
    }
}
