using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using DevPilot.Core.Breaks;

namespace DevPilot.UI.Breaks;

/// <summary>
/// Draws a looping stick-figure animation of an exercise (see <see cref="FigureAnimations"/>): one monochrome line figure,
/// the floor or wall of the scene, and props such as a ball. Runs only while it is visible and has an animation.
/// </summary>
public sealed class FigureView : FrameworkElement
{
    private Pen _dim = Freeze(new Pen(new SolidColorBrush(Color.FromArgb(0x70, 0xE8, 0xE9, 0xEB)), 1.2));
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private FigureAnimation? _animation;
    private bool _paused;
    private double _frozenAt;
    private Pen _line = Freeze(new Pen(Brushes.White, 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round });
    private Brush? _accent;
    private Brush _ink = Brushes.White;

    public static readonly DependencyProperty AnimationIdProperty = DependencyProperty.Register(nameof(AnimationId), typeof(string), typeof(FigureView),
        new PropertyMetadata(string.Empty, (d, e) => ((FigureView)d).Play(e.NewValue as string)));

    /// <summary>Colour of the figure; white by default (dark break screen), a dark brush on the light settings page.</summary>
    public static readonly DependencyProperty InkProperty = DependencyProperty.Register(nameof(Ink), typeof(Brush), typeof(FigureView),
        new PropertyMetadata(Brushes.White, (d, e) => ((FigureView)d).SetInk(e.NewValue as Brush)));

    public Brush Ink { get => (Brush)GetValue(InkProperty); set => SetValue(InkProperty, value); }

    private void SetInk(Brush? ink)
    {
        _ink = ink ?? Brushes.White;
        var faint = _ink.CloneCurrentValue();
        faint.Opacity = 0.4;
        faint.Freeze();
        _dim = Freeze(new Pen(faint, 1.2));
        InvalidateVisual();
    }

    /// <summary>Binding-friendly way to pick the animation (the exercise editor preview).</summary>
    public string AnimationId { get => (string)GetValue(AnimationIdProperty); set => SetValue(AnimationIdProperty, value); }

    public FigureView()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = false;
        Loaded += (_, _) => CompositionTarget.Rendering += OnRender;
        Unloaded += (_, _) => CompositionTarget.Rendering -= OnRender;
    }

    /// <summary>Sets the animation by id (empty or unknown hides the view) and restarts it.</summary>
    public void Play(string? id, bool paused = false)
    {
        var anim = FigureAnimations.Find(id);
        if (!ReferenceEquals(anim, _animation)) _clock.Restart();
        _animation = anim;
        if (paused && !_paused) _frozenAt = _clock.Elapsed.TotalSeconds;
        _paused = paused;
        Visibility = anim is null ? Visibility.Collapsed : Visibility.Visible;
        InvalidateVisual();
    }

    public void SetAccent(Brush accent) { _accent = accent; InvalidateVisual(); }

    private void OnRender(object? sender, EventArgs e)
    {
        if (_animation is null || _paused || !IsVisible) return;
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize) =>
        new(double.IsInfinity(availableSize.Width) ? 320 : availableSize.Width, double.IsInfinity(availableSize.Height) ? 224 : availableSize.Height);

    protected override void OnRender(DrawingContext dc)
    {
        if (_animation is not { } anim) return;
        double scale = Math.Min(ActualWidth / FigureMath.ViewWidth, ActualHeight / FigureMath.ViewHeight);
        if (scale <= 0) return;
        double ox = (ActualWidth - FigureMath.ViewWidth * scale) / 2 - FigureMath.ViewX * scale;
        double oy = (ActualHeight - FigureMath.ViewHeight * scale) / 2 - FigureMath.ViewY * scale;
        Point P(double x, double y) => new(ox + x * scale, oy + y * scale);

        foreach (var seg in anim.Scene) dc.DrawLine(_dim, P(seg[0], seg[1]), P(seg[2], seg[3]));

        double t = _paused ? _frozenAt : _clock.Elapsed.TotalSeconds;
        var frame = FigureMath.Compute(anim, FigureMath.Sample(anim, t));
        foreach (var p in frame.Props)
            dc.DrawEllipse(_accent ?? _ink, null, P(p[0], p[1]), p[2] * scale, p[2] * scale);
        var pen = new Pen(_ink, Math.Max(2, 2.6 * scale / 2.2)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        foreach (var line in frame.Lines)
        {
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(P(line[0].X, line[0].Y), false, false);
                for (int i = 1; i < line.Length; i++) c.LineTo(P(line[i].X, line[i].Y), true, true);
            }
            g.Freeze();
            dc.DrawGeometry(null, pen, g);
        }
        dc.DrawEllipse(null, pen, P(frame.Head.X, frame.Head.Y), frame.HeadRadius * scale, frame.HeadRadius * scale);
    }

    private static Pen Freeze(Pen p) { p.Freeze(); return p; }
}
