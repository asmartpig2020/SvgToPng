using System;
using System.IO;
using System.Windows.Media.Imaging;
using SkiaSharp;
using Svg.Skia;

namespace SvgToPng.Services;

public static class SvgConverter
{
    public static (SKSvg svg, float originalWidth, float originalHeight) LoadSvg(string svgContent)
    {
        var svg = new SKSvg();
        
        if (File.Exists(svgContent))
        {
            svg.Load(svgContent);
        }
        else
        {
            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(svgContent));
            svg.Load(stream);
        }

        if (svg.Picture == null)
            throw new InvalidOperationException("无法解析SVG内容");

        float width = svg.Picture.CullRect.Width;
        float height = svg.Picture.CullRect.Height;

        return (svg, width, height);
    }

    public static SKBitmap RenderToBitmap(SKSvg svg, int outputWidth, int outputHeight, bool strictResolution, float originalWidth, float originalHeight)
    {
        float scaleX, scaleY;

        if (strictResolution)
        {
            scaleX = outputWidth / originalWidth;
            scaleY = outputHeight / originalHeight;
        }
        else
        {
            float scale = Math.Min(outputWidth / originalWidth, outputHeight / originalHeight);
            scaleX = scale;
            scaleY = scale;
        }

        int actualWidth = strictResolution ? outputWidth : (int)(originalWidth * scaleX);
        int actualHeight = strictResolution ? outputHeight : (int)(originalHeight * scaleY);

        var info = new SKImageInfo(actualWidth, actualHeight);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;

        canvas.Scale(scaleX, scaleY);
        canvas.DrawPicture(svg.Picture);

        return SKBitmap.FromImage(surface.Snapshot());
    }

    public static void SavePng(SKBitmap bitmap, string filePath)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = File.OpenWrite(filePath);
        data.SaveTo(stream);
    }

    public static BitmapSource ToBitmapSource(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = new MemoryStream();
        data.SaveTo(stream);
        stream.Position = 0;

        var bitmapImage = new BitmapImage();
        bitmapImage.BeginInit();
        bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
        bitmapImage.StreamSource = stream;
        bitmapImage.EndInit();
        bitmapImage.Freeze();

        return bitmapImage;
    }
}
