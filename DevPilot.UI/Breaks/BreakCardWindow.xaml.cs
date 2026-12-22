using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace DevPilot.UI.Breaks;

/// <summary>
/// Small card in the corner: the notice before a reminder ("in 2 min: …", Start / Postpone) and the countdown of a
/// short reminder shown as a card. Never takes the focus, so typing in a meeting chat is not interrupted.
/// </summary>
public partial class BreakCardWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WM_MOUSEACTIVATE = 0x0021;
    private const int MA_NOACTIVATE = 3;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")] private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")] private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    public BreakCardWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64() | WS_EX_NOACTIVATE));
            HwndSource.FromHwnd(hwnd)?.AddHook((IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
            {
                if (msg != WM_MOUSEACTIVATE) return IntPtr.Zero;
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            });
        };
        SizeChanged += (_, _) => Place();
    }

    /// <summary>Identifies what the card shows, so the controller only rebuilds the buttons when it changes.</summary>
    public DevPilot.Models.NoticeCorner Corner { get; set; } = DevPilot.Models.NoticeCorner.TopLeft;

    public string Key { get; private set; } = string.Empty;

    public void SetContent(string key, string glyph, string title, string detail, string? steps, string? hint,
        IReadOnlyList<(string Label, bool Primary, Action Run)> buttons)
    {
        GlyphText.Text = glyph;
        TitleText.Text = title;
        DetailText.Text = detail;
        StepsText.Text = steps ?? string.Empty;
        StepsText.Visibility = string.IsNullOrWhiteSpace(steps) ? Visibility.Collapsed : Visibility.Visible;
        SetHint(hint);
        if (key == Key) return;
        Key = key;
        ButtonsPanel.Children.Clear();
        foreach (var (label, primary, run) in buttons)
        {
            var b = new Button
            {
                Content = label,
                Padding = new Thickness(12, 4, 12, 4),
                Margin = new Thickness(0, 0, 6, 6),
                Style = (Style)FindResource(primary ? "AccentButton" : typeof(Button)),
            };
            b.Click += (_, _) => run();
            ButtonsPanel.Children.Add(b);
        }
        ButtonsPanel.Visibility = buttons.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    public void SetCountdown(string text) => CountdownText.Text = text;

    public void SetHint(string? hint)
    {
        HintText.Text = hint ?? string.Empty;
        HintText.Visibility = string.IsNullOrWhiteSpace(hint) ? Visibility.Collapsed : Visibility.Visible;
    }

    public void ShowQuietly()
    {
        if (!IsVisible) Show();
        Place();
    }

    private void Place()
    {
        var a = SystemParameters.WorkArea;
        (Left, Top) = DevPilot.Core.Breaks.NoticePlacement.Place(Corner, a.Left, a.Top, a.Right, a.Bottom, ActualWidth, ActualHeight, 12);
    }
}
