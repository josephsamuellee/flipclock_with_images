namespace FlipClockScreensaver;

internal sealed record ScreensaverCommand(ScreensaverMode Mode, IntPtr PreviewWindowHandle)
{
    public static ScreensaverCommand Parse(string[] args)
    {
        if (args.Length == 0)
        {
            return new ScreensaverCommand(ScreensaverMode.Configure, IntPtr.Zero);
        }

        var first = args[0].Trim();
        if (first.Length == 0)
        {
            return new ScreensaverCommand(ScreensaverMode.Configure, IntPtr.Zero);
        }

        var normalized = first.Replace('-', '/');
        var command = char.ToLowerInvariant(normalized.Length > 1 ? normalized[1] : normalized[0]);

        return command switch
        {
            's' => new ScreensaverCommand(ScreensaverMode.FullScreen, IntPtr.Zero),
            'p' => new ScreensaverCommand(ScreensaverMode.Preview, ParsePreviewHandle(normalized, args)),
            'c' => new ScreensaverCommand(ScreensaverMode.Configure, IntPtr.Zero),
            _ => new ScreensaverCommand(ScreensaverMode.Configure, IntPtr.Zero)
        };
    }

    private static IntPtr ParsePreviewHandle(string firstArg, string[] args)
    {
        var handleText = string.Empty;
        var separatorIndex = firstArg.IndexOf(':', StringComparison.Ordinal);

        if (separatorIndex >= 0 && separatorIndex + 1 < firstArg.Length)
        {
            handleText = firstArg[(separatorIndex + 1)..];
        }
        else if (args.Length > 1)
        {
            handleText = args[1];
        }

        return long.TryParse(handleText, out var handle)
            ? new IntPtr(handle)
            : IntPtr.Zero;
    }
}

internal enum ScreensaverMode
{
    Configure,
    FullScreen,
    Preview
}
