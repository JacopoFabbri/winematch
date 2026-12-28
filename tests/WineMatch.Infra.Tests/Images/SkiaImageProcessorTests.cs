using SkiaSharp;
using WineMatch.Infra.Images;
using WineMatch.Infra.Images.IMPL;

namespace WineMatch.Infra.Tests.Images;

public sealed class SkiaImageProcessorTests
{
    private static readonly ImageVariant Full = new("full", ImageFitMode.Fit, 100);
    private static readonly ImageVariant Thumb = new("thumb", ImageFitMode.Square, 40);

    private readonly SkiaImageProcessor _processor = new();

    [Fact]
    public void Png_IsReducedToWebP_FitAndSquare()
    {
        var png = Encode(Halves(400, 200), SKEncodedImageFormat.Png);

        var result = _processor.Process(png, new ImageProcessRequest([Full, Thumb], ImageProcessRequest.DefaultMaxPixels));

        Assert.Equal((100, 50), (result[0].Width, result[0].Height));
        Assert.Equal((40, 40), (result[1].Width, result[1].Height));
        Assert.All(result, IsWebP);
    }

    [Fact]
    public void SmallImage_IsNeverEnlarged()
    {
        var png = Encode(Halves(30, 20), SKEncodedImageFormat.Png);

        var result = _processor.Process(png, new ImageProcessRequest([Full, Thumb], ImageProcessRequest.DefaultMaxPixels));

        Assert.Equal((30, 20), (result[0].Width, result[0].Height));
        Assert.Equal((20, 20), (result[1].Width, result[1].Height));
    }

    [Fact]
    public void JpegWithExifOrientation6_IsTurnedClockwise()
    {
        // Stored landscape, left half red and right half blue; orientation 6 shows it turned 90 degrees clockwise,
        // so the red half ends at the top.
        var jpeg = WithOrientation(Encode(Halves(400, 200), SKEncodedImageFormat.Jpeg), 6);

        var full = _processor.Process(jpeg, new ImageProcessRequest([Full], ImageProcessRequest.DefaultMaxPixels))[0];

        Assert.Equal((50, 100), (full.Width, full.Height));
        using var decoded = SKBitmap.Decode(full.WebP);
        Assert.True(IsRed(decoded.GetPixel(25, 10)));
        Assert.True(IsBlue(decoded.GetPixel(25, 90)));
    }

    [Fact]
    public void LargeJpeg_IsDecodedReduced_AndStillCoversTheVariant()
    {
        var jpeg = Encode(Halves(1600, 1200), SKEncodedImageFormat.Jpeg);

        var result = _processor.Process(jpeg, new ImageProcessRequest([new ImageVariant("full", ImageFitMode.Fit, 700)], ImageProcessRequest.DefaultMaxPixels));

        Assert.Equal((700, 525), (result[0].Width, result[0].Height));
    }

    [Fact]
    public void TooManyPixels_IsRejectedFromTheHeader()
    {
        var png = Encode(Halves(400, 200), SKEncodedImageFormat.Png);

        Assert.Throws<ImageInvalidException>(() => _processor.Process(png, new ImageProcessRequest([Full], 400 * 200 - 1)));
    }

    [Theory]
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0, 0, 0, 0, 0, 0 })]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4, 5 })]
    [InlineData(new byte[] { 1, 2, 3 })]
    public void OtherFormatsAndCorruptFiles_AreRejected(byte[] content)
    {
        Assert.Throws<ImageInvalidException>(() => _processor.Process(content, new ImageProcessRequest([Full], ImageProcessRequest.DefaultMaxPixels)));
    }

    private static SKBitmap Halves(int width, int height)
    {
        var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        using var red = new SKPaint { Color = SKColors.Red };
        using var blue = new SKPaint { Color = SKColors.Blue };
        canvas.DrawRect(0, 0, width / 2f, height, red);
        canvas.DrawRect(width / 2f, 0, width / 2f, height, blue);
        return bitmap;
    }

    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format)
    {
        using (bitmap)
        {
            using var data = bitmap.Encode(format, 90);
            return data.ToArray();
        }
    }

    /// <summary>Inserts an APP1 EXIF segment with only the orientation tag right after the JPEG start marker.</summary>
    private static byte[] WithOrientation(byte[] jpeg, ushort orientation)
    {
        byte[] exif =
        [
            .. "Exif\0\0"u8,
            .. "MM"u8, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01,
            0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, (byte)(orientation >> 8), (byte)orientation, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,
        ];
        var length = exif.Length + 2;
        byte[] segment = [0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. exif];
        return [.. jpeg.AsSpan(0, 2), .. segment, .. jpeg.AsSpan(2)];
    }

    private static void IsWebP(ProcessedImage image)
    {
        Assert.Equal("RIFF"u8.ToArray(), image.WebP[..4]);
        Assert.Equal("WEBP"u8.ToArray(), image.WebP[8..12]);
    }

    private static bool IsRed(SKColor color)
    {
        return color.Red > 200 && color.Blue < 60;
    }

    private static bool IsBlue(SKColor color)
    {
        return color.Blue > 200 && color.Red < 60;
    }
}
