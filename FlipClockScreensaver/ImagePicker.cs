using System.IO;

namespace FlipClockScreensaver;

public static class ImagePicker
{
    private static readonly string[] Extensions =
        [".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp", ".tif", ".tiff"];

    public static IReadOnlyList<string> ListImages(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return Array.Empty<string>();

        try
        {
            return Directory.EnumerateFiles(directory, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .ToList();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    public static string? PickRandom(string directory, Random rng)
    {
        var list = ListImages(directory);
        if (list.Count == 0) return null;
        return list[rng.Next(list.Count)];
    }
}
