using System;
using System.IO;

namespace ObuvStore.WinForms.Infrastructure;

internal static class AppPaths
{
    public static string BaseDirectory => AppDomain.CurrentDomain.BaseDirectory;

    public static string ProductImagesDirectory
    {
        get
        {
            var path = Path.Combine(BaseDirectory, "ProductImages");
            Directory.CreateDirectory(path);
            return path;
        }
    }

    public static string PlaceholderImagePath => Path.Combine(BaseDirectory, "Assets", "Resources", "picture.png");

    public static string LogoPath => Path.Combine(BaseDirectory, "Assets", "Resources", "Icon.png");

    public static string ResolveImagePath(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return PlaceholderImagePath;
        }

        var fullPath = Path.Combine(BaseDirectory, relativePath);
        return File.Exists(fullPath) ? fullPath : PlaceholderImagePath;
    }
}
