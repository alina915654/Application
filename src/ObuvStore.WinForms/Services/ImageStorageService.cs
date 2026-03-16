using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using ObuvStore.WinForms.Infrastructure;

namespace ObuvStore.WinForms.Services;

internal sealed class ImageStorageService
{
    public string SaveImage(string sourcePath, string article, string? oldRelativePath)
    {
        var fileName = "product_" + article + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".jpg";
        var targetPath = Path.Combine(AppPaths.ProductImagesDirectory, fileName);

        using (var sourceImage = Image.FromFile(sourcePath))
        using (var bitmap = new Bitmap(300, 200))
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.Clear(Color.White);

            var scale = Math.Min(300f / sourceImage.Width, 200f / sourceImage.Height);
            var width = (int)(sourceImage.Width * scale);
            var height = (int)(sourceImage.Height * scale);
            var x = (300 - width) / 2;
            var y = (200 - height) / 2;

            graphics.DrawImage(sourceImage, x, y, width, height);
            bitmap.Save(targetPath, ImageFormat.Jpeg);
        }

        DeleteImage(oldRelativePath);
        return Path.Combine("ProductImages", fileName);
    }

    public void DeleteImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var fullPath = Path.Combine(AppPaths.BaseDirectory, relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
