using SkiaSharp;
using WineMatch.Infra.Images.INT;

namespace WineMatch.Infra.Images.IMPL;

public sealed class SkiaPlaceholderImageGenerator : IPlaceholderImageGenerator
{
    private const int Shapes = 3;
    private const int HueStep = 35;
    private const float Saturation = 45;
    private const float DarkLightness = 30;
    private const float LightLightness = 70;
    private const float ShapeLightness = 85;
    private const byte ShapeAlpha = 110;
    private const int FullCircle = 360;
    private const int PngQuality = 100;

    public byte[] CreatePng(int width, int height, int hue)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        using var background = new SKPaint();
        background.Shader = SKShader.CreateLinearGradient(
            new SKPoint(0, 0),
            new SKPoint(width, height),
            [SKColor.FromHsl(hue % FullCircle, Saturation, DarkLightness), SKColor.FromHsl((hue + HueStep) % FullCircle, Saturation, LightLightness)],
            SKShaderTileMode.Clamp);
        canvas.DrawRect(0, 0, width, height, background);

        using var shape = new SKPaint { IsAntialias = true };
        var side = Math.Min(width, height);
        for (var i = 0; i < Shapes; i++)
        {
            shape.Color = SKColor.FromHsl((hue + (HueStep * (i + 2))) % FullCircle, Saturation, ShapeLightness).WithAlpha(ShapeAlpha);
            var x = width * (i + 1) / (Shapes + 1f);
            var y = height * (i % 2 == 0 ? 0.4f : 0.6f);
            canvas.DrawCircle(x, y, side * (0.12f + (0.06f * i)), shape);
        }

        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        return png.ToArray();
    }
}
