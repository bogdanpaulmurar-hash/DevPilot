using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using DevPilot.Core.Breaks;
using DevPilot.UI.Services;

namespace DevPilot.UI.Breaks;

/// <summary>
/// Semi-dark full-screen cover of one monitor during a break: countdown, current exercise, and the emergency skip
/// (hold the button; past the daily allowance type "skip" as well). Covers the monitor so clicks do not reach the
/// apps underneath; the controller keeps the keyboard focus here while the break runs.
/// </summary>
public partial class BreakOverlayWindow : Window
{
    private static readonly IntPtr HwndTopmost = new(-1);
    private readonly ScreenInfo _screen;
    private readonly DispatcherTimer _hold = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private DateTime _holdStart;
    private bool _holding;

    /// <summary>Hold completed (or the word typed): the controller decides whether that is enough.</summary>
    public event EventHandler<string?>? SkipRequested;
    public event EventHandler? NextRequested;

    public TimeSpan HoldTime { get; set; } = TimeSpan.FromSeconds(3);
    public ScreenInfo Screen => _screen;
    public IntPtr Handle { get; private set; }

    public BreakOverlayWindow(ScreenInfo screen, double opacity)
    {
        _screen = screen;
        InitializeComponent();
        Shade.Opacity = opacity;
        Left = screen.Left;
        Top = screen.Top;
        SourceInitialized += (_, _) =>
        {
            Handle = new WindowInteropHelper(this).Handle;
            FitScreen();
        };
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(FitScreen, DispatcherPriority.Render);
        Loaded += (_, _) => FitScreen();
        _hold.Tick += (_, _) =>
        {
            var p = (DateTime.UtcNow - _holdStart).TotalMilliseconds / Math.Max(1, HoldTime.TotalMilliseconds);
            SkipProgress.Value = Math.Min(1, p);
            if (p < 1) return;
            StopHold();
            SkipRequested?.Invoke(this, null);
        };
        PreviewKeyDown += (_, e) =>
        {
            // Alt+F4 must not close one cover and leave the break half-shown.
            if (e.Key == Key.System && e.SystemKey == Key.F4) e.Handled = true;
        };
    }

    /// <summary>Pixels of the monitor (mixed-DPI safe: applied again after a DPI change).</summary>
    public void FitScreen()
    {
        if (Handle == IntPtr.Zero) return;
        Native.SetWindowPos(Handle, HwndTopmost, _screen.Left, _screen.Top, _screen.Width, _screen.Height, Native.SWP_NOACTIVATE);
    }

    public void SetBreak(string title, string message, string foot, bool showNext)
    {
        TitleText.Text = title;
        MessageText.Text = message;
        MessageText.Visibility = string.IsNullOrWhiteSpace(message) ? Visibility.Collapsed : Visibility.Visible;
        FootText.Text = foot;
        NextButton.Visibility = showNext ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>The fixed texts of the overlay in the break language.</summary>
    public void SetTexts(string next, string hold, string prompt, string end)
    {
        NextButton.Content = next;
        SkipLabel.Text = hold;
        ConfirmPrompt.Text = prompt;
        EndButton.Content = end;
    }

    public void SetTime(string countdown, double progress) { CountdownText.Text = countdown; Progress.Value = progress; }

    public void SetStep(string title, string steps, string clock, string next, bool canGoNext, string setLabel = "", string animation = "", bool resting = false)
    {
        SetText.Text = setLabel;
        SetText.Visibility = string.IsNullOrEmpty(setLabel) ? Visibility.Collapsed : Visibility.Visible;
        Figure.Play(animation, resting);
        StepTitle.Text = title;
        StepText.Text = steps;
        StepClock.Text = clock;
        NextText.Text = next;
        NextText.Visibility = string.IsNullOrWhiteSpace(next) ? Visibility.Collapsed : Visibility.Visible;
        NextButton.IsEnabled = canGoNext;
    }

    public void SetSkipLabel(string label) => SkipLabel.Text = label;

    /// <summary>Shows the "type skip" box (the daily allowance of plain skips is used up).</summary>
    public void AskForWord()
    {
        ConfirmPanel.Visibility = Visibility.Visible;
        Activate();
        ConfirmBox.Focus();
    }

    public void RejectWord()
    {
        ConfirmBox.Clear();
        ConfirmBox.Focus();
    }

    private void OnNext(object sender, RoutedEventArgs e) => NextRequested?.Invoke(this, EventArgs.Empty);

    private void OnSkipDown(object sender, MouseButtonEventArgs e) { StartHold(); e.Handled = true; }
    private void OnSkipUp(object sender, MouseButtonEventArgs e) => StopHold();
    private void OnSkipLeave(object sender, MouseEventArgs e) => StopHold();
    private void OnSkipTouchDown(object? sender, TouchEventArgs e) { StartHold(); e.Handled = true; }
    private void OnSkipTouchUp(object? sender, TouchEventArgs e) => StopHold();

    private void StartHold()
    {
        _holding = true;
        _holdStart = DateTime.UtcNow;
        _hold.Start();
    }

    private void StopHold()
    {
        if (!_holding) return;
        _holding = false;
        _hold.Stop();
        SkipProgress.Value = 0;
    }

    private void OnConfirm(object sender, RoutedEventArgs e) => SkipRequested?.Invoke(this, ConfirmBox.Text);

    private void OnConfirmKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        SkipRequested?.Invoke(this, ConfirmBox.Text);
    }

    protected override void OnClosed(EventArgs e)
    {
        _hold.Stop();
        base.OnClosed(e);
    }
}
