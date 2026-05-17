using System.IO;
using System.Windows;

namespace FlipClockScreensaver;

public partial class ConfigWindow : Window
{
    public ConfigWindow()
    {
        InitializeComponent();
        var s = SaverSettings.Load();
        FolderBox.Text = string.IsNullOrWhiteSpace(s.ImageDirectory) ? SaverSettings.DefaultImageDirectory : s.ImageDirectory;
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        var path = FolderBox.Text.Trim();
        if (string.IsNullOrEmpty(path))
            path = SaverSettings.DefaultImageDirectory;

        try
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not create or access that folder:\n" + ex.Message, Title,
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var settings = new SaverSettings { ImageDirectory = path };
        settings.Save();
        DialogResult = true;
        Close();
    }
}
