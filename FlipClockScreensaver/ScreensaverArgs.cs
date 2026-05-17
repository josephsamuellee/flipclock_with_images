namespace FlipClockScreensaver;

public enum ScreensaverMode
{
    FullScreen,
    Configure,
    Preview
}

public sealed class ScreensaverArgs
{
    public ScreensaverMode Mode { get; init; }
    public IntPtr PreviewParentHandle { get; init; }

    public static ScreensaverArgs Parse(string[] args)
    {
        var mode = ScreensaverMode.FullScreen;
        IntPtr previewHwnd = IntPtr.Zero;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i].Trim();
            if (a.Length == 0) continue;

            if (a.Equals("/c", StringComparison.OrdinalIgnoreCase) ||
                a.Equals("/config", StringComparison.OrdinalIgnoreCase))
            {
                mode = ScreensaverMode.Configure;
                break;
            }

            if (a.Equals("/p", StringComparison.OrdinalIgnoreCase) ||
                a.Equals("/l", StringComparison.OrdinalIgnoreCase))
            {
                mode = ScreensaverMode.Preview;
                if (i + 1 < args.Length && long.TryParse(args[i + 1], out var hwnd))
                    previewHwnd = new IntPtr(hwnd);
                break;
            }

            if (a.Equals("/s", StringComparison.OrdinalIgnoreCase))
            {
                mode = ScreensaverMode.FullScreen;
                break;
            }
        }

        return new ScreensaverArgs { Mode = mode, PreviewParentHandle = previewHwnd };
    }
}
