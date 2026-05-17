using System.IO;
using System.Windows;

namespace FlipClockScreensaver;

public partial class App : Application
{
    private void OnStartup(object sender, StartupEventArgs e)
    {
        var parsed = ScreensaverArgs.Parse(e.Args);

        if (parsed.Mode == ScreensaverMode.Configure)
        {
            new ConfigWindow().ShowDialog();
            Shutdown();
            return;
        }

        if (parsed.Mode == ScreensaverMode.Preview && parsed.PreviewParentHandle != IntPtr.Zero)
        {
            var preview = new MainWindow(MainWindow.ScreensaverLaunchMode.Preview, parsed.PreviewParentHandle);
            preview.Show();
            return;
        }

        var saver = new MainWindow(MainWindow.ScreensaverLaunchMode.FullScreen, IntPtr.Zero);
        saver.Show();
    }
}
