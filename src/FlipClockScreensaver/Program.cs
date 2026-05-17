namespace FlipClockScreensaver;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var command = ScreensaverCommand.Parse(args);

        switch (command.Mode)
        {
            case ScreensaverMode.FullScreen:
                RunFullScreen();
                break;
            case ScreensaverMode.Preview:
                RunPreview(command.PreviewWindowHandle);
                break;
            case ScreensaverMode.Configure:
            default:
                ShowConfigurationMessage();
                break;
        }
    }

    private static void RunFullScreen()
    {
        var forms = Screen.AllScreens
            .Select(screen => new ScreensaverForm(screen.Bounds, isPreview: false))
            .ToArray();

        RunForms(forms);
    }

    private static void RunPreview(IntPtr previewWindowHandle)
    {
        if (previewWindowHandle == IntPtr.Zero ||
            !NativeMethods.GetClientRect(previewWindowHandle, out var previewBounds))
        {
            return;
        }

        var form = new ScreensaverForm(
            new Rectangle(0, 0, previewBounds.Width, previewBounds.Height),
            isPreview: true);

        form.Load += (_, _) =>
        {
            NativeMethods.SetParent(form.Handle, previewWindowHandle);
            var style = NativeMethods.GetWindowLong(form.Handle, NativeMethods.GwlStyle);
            NativeMethods.SetWindowLong(form.Handle, NativeMethods.GwlStyle, style | NativeMethods.WsChild);
            form.Bounds = new Rectangle(0, 0, previewBounds.Width, previewBounds.Height);
        };

        RunForms([form]);
    }

    private static void RunForms(IReadOnlyList<ScreensaverForm> forms)
    {
        if (forms.Count == 0)
        {
            return;
        }

        using var context = new ScreensaverApplicationContext(forms);
        Application.Run(context);
    }

    private static void ShowConfigurationMessage()
    {
        MessageBox.Show(
            """
            Flip Clock Screensaver

            Images are loaded from C:\images.
            Add .jpg, .jpeg, .png, .bmp, .gif, or .webp files to that folder.

            The screensaver alternates every 30 seconds:
            - 24-hour flip clock
            - One random image from C:\images
            """,
            "Flip Clock Screensaver",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }
}
