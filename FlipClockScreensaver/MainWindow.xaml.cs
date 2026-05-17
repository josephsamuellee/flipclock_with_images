using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace FlipClockScreensaver;

public partial class MainWindow : Window
{
    public enum ScreensaverLaunchMode
    {
        FullScreen,
        Preview
    }

    private const double ClockPhaseSeconds = 30;
    private const double ImagePhaseSeconds = 30;
    private const double CycleSeconds = ClockPhaseSeconds + ImagePhaseSeconds;

    private readonly ScreensaverLaunchMode _launchMode;
    private readonly IntPtr _previewParent;
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _stopwatch = new();
    private readonly Random _random = new();
    private readonly SaverSettings _settings;

    private Point _lastMouse;
    private bool _firstMouseMove = true;
    private bool _inImagePhase;

    public MainWindow(ScreensaverLaunchMode launchMode, IntPtr previewParent)
    {
        InitializeComponent();
        _launchMode = launchMode;
        _previewParent = previewParent;
        _settings = SaverSettings.Load();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += OnTimerTick;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_launchMode == ScreensaverLaunchMode.FullScreen)
        {
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;
            WindowState = WindowState.Normal;
            Cursor = Cursors.None;
        }
        else
        {
            ApplyPreviewPlacement();
        }

        if (_launchMode == ScreensaverLaunchMode.Preview && _previewParent != IntPtr.Zero)
        {
            var helper = new WindowInteropHelper(this);
            helper.EnsureHandle();
            var hwnd = helper.Handle;

            var style = NativeMethods.GetWindowLong(hwnd, NativeMethods.GwlStyle);
            style = style & ~(NativeMethods.WsPopup | NativeMethods.WsCaption | NativeMethods.WsThickframe) | NativeMethods.WsChild;
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GwlStyle, style);
            NativeMethods.SetParent(hwnd, _previewParent);

            var sync = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            sync.Tick += (_, _) => ApplyPreviewPlacement();
            sync.Start();
        }

        _stopwatch.Start();

        ApplyTimeDigits(DateTime.Now, animate: false);
        EnableDigitAnimations(true);

        _timer.Start();
        PreviewKeyDown += (_, args) => TryCloseSaver(args);
        KeyDown += (_, args) => TryCloseSaver(args);
        MouseDown += (_, _) => TryCloseSaver();
        MouseWheel += (_, _) => TryCloseSaver();
        MouseMove += OnMouseMove;
    }

    private void ApplyPreviewPlacement()
    {
        if (_previewParent == IntPtr.Zero) return;
        if (!NativeMethods.GetClientRect(_previewParent, out var rect)) return;

        var helper = new WindowInteropHelper(this);
        if (helper.Handle == IntPtr.Zero) return;

        NativeMethods.MoveWindow(helper.Handle, 0, 0, rect.Width, rect.Height, true);
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _timer.Stop();
    }

    private void EnableDigitAnimations(bool enabled)
    {
        DigitHourTens.AnimateChanges = enabled;
        DigitHourOnes.AnimateChanges = enabled;
        DigitMinuteTens.AnimateChanges = enabled;
        DigitMinuteOnes.AnimateChanges = enabled;
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var elapsed = _stopwatch.Elapsed.TotalSeconds;
        var phasePosition = elapsed % CycleSeconds;
        var shouldShowImage = phasePosition >= ClockPhaseSeconds;

        if (shouldShowImage != _inImagePhase)
        {
            _inImagePhase = shouldShowImage;
            if (_inImagePhase)
                EnterImagePhase();
            else
                EnterClockPhase();
        }

        var now = DateTime.Now;
        if (!_inImagePhase && ShouldRefreshClockDigits(now))
            ApplyTimeDigits(now, animate: true);
        else if (_inImagePhase && ShouldRefreshClockDigits(now))
            ApplyTimeDigits(now, animate: false);
    }

    private DateTime _lastRenderedClock = DateTime.MinValue;

    private bool ShouldRefreshClockDigits(DateTime now)
    {
        return now.Hour != _lastRenderedClock.Hour || now.Minute != _lastRenderedClock.Minute;
    }

    private void EnterClockPhase()
    {
        BackgroundImage.Visibility = Visibility.Collapsed;
        ClockHost.Visibility = Visibility.Visible;
        HintText.Visibility = Visibility.Collapsed;

        var now = DateTime.Now;
        ApplyTimeDigits(now, animate: true);
    }

    private void EnterImagePhase()
    {
        var path = ImagePicker.PickRandom(_settings.ImageDirectory, _random);
        if (string.IsNullOrEmpty(path))
        {
            HintText.Text = $"No images found in:{Environment.NewLine}{_settings.ImageDirectory}";
            HintText.Visibility = Visibility.Visible;
            ClockHost.Visibility = Visibility.Collapsed;
            BackgroundImage.Visibility = Visibility.Collapsed;
            return;
        }

        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path);
            bmp.EndInit();
            bmp.Freeze();
            BackgroundImage.Source = bmp;
            BackgroundImage.Visibility = Visibility.Visible;
            ClockHost.Visibility = Visibility.Collapsed;
            HintText.Visibility = Visibility.Collapsed;
        }
        catch
        {
            HintText.Text = "Could not load image.";
            HintText.Visibility = Visibility.Visible;
            ClockHost.Visibility = Visibility.Collapsed;
            BackgroundImage.Visibility = Visibility.Collapsed;
        }
    }

    private void ApplyTimeDigits(DateTime now, bool animate)
    {
        var prevAnimate = DigitHourTens.AnimateChanges;
        EnableDigitAnimations(animate);

        var h = now.Hour;
        var m = now.Minute;
        DigitHourTens.Digit = (char)('0' + h / 10);
        DigitHourOnes.Digit = (char)('0' + h % 10);
        DigitMinuteTens.Digit = (char)('0' + m / 10);
        DigitMinuteOnes.Digit = (char)('0' + m % 10);

        _lastRenderedClock = now;
        EnableDigitAnimations(prevAnimate);
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_launchMode == ScreensaverLaunchMode.Preview) return;

        var pos = e.GetPosition(this);
        if (_firstMouseMove)
        {
            _lastMouse = pos;
            _firstMouseMove = false;
            return;
        }

        var dx = pos.X - _lastMouse.X;
        var dy = pos.Y - _lastMouse.Y;
        if (dx * dx + dy * dy > 36)
            TryCloseSaver();
    }

    private void TryCloseSaver(KeyEventArgs? args = null)
    {
        if (_launchMode == ScreensaverLaunchMode.Preview) return;
        args?.Handled = true;
        Close();
    }

    private void TryCloseSaver()
    {
        if (_launchMode == ScreensaverLaunchMode.Preview) return;
        Close();
    }
}
