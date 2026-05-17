using System.IO;
using System.Text.Json;

namespace FlipClockScreensaver;

public sealed class SaverSettings
{
    public const string DefaultImageDirectory = @"C:\images";

    private static string ConfigPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FlipClockScreensaver", "settings.json");

    public string ImageDirectory { get; set; } = DefaultImageDirectory;

    public static SaverSettings Load()
    {
        try
        {
            if (!File.Exists(ConfigPath)) return new SaverSettings();
            var json = File.ReadAllText(ConfigPath);
            var loaded = JsonSerializer.Deserialize<SaverSettings>(json);
            return loaded ?? new SaverSettings();
        }
        catch
        {
            return new SaverSettings();
        }
    }

    public void Save()
    {
        var dir = Path.GetDirectoryName(ConfigPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigPath, json);
    }
}
