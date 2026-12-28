using SkiaSharp;
using WineMatch.Infra.Images.INT;

namespace WineMatch.Infra.Images.IMPL;

/// <summary>
/// SkiaSharp: the format is checked on the first bytes (never the extension or the browser's content type), the size
/// on the header, then the image is decoded already reduced (JPEG in eighths) to a scale that still covers the largest
/// variant, turned by its EXIF orientation (<see cref="SKCodec"/> does not do it) and encoded as WebP.
/// </summary>
public sealed class SkiaImageProcessor : IImageProcessor
{
    private const int WebPQuality = 82;
    private const int ScaleSteps = 8;

    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] RiffSignature = "RIFF"u8.ToArray();
    private static readonly byte[] WebPSignature = "WEBP"u8.ToArray();

    public IReadOnlyList<ProcessedImage> Process(byte[] content, ImageProcessRequest request)
    {
        if (!HasAcceptedSignature(content))
        {
            throw new ImageInvalidException("Not a JPEG, PNG or WebP image.");
        }

        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data) ?? throw new ImageInvalidException("The image header cannot be read.");
        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > request.MaxPixels)
        {
            throw new ImageInvalidException($"The image has {info.Width}x{info.Height} pixels, over the limit.");
        }

        var swaps = SwapsSides(codec.EncodedOrigin);
        using var decoded = Decode(codec, NeededScale(info, swaps, request.Variants));
        using var oriented = Orient(decoded, codec.EncodedOrigin, swaps);
        using var image = SKImage.FromBitmap(oriented);
        var results = new List<ProcessedImage>(request.Variants.Count);
        foreach (var variant in request.Variants)
        {
            results.Add(Render(image, variant));
        }

        return results;
    }

    private static bool HasAcceptedSignature(byte[] content)
    {
        var span = content.AsSpan();
        return span.StartsWith(JpegSignature)
            || span.StartsWith(PngSignature)
            || (span.Length >= 12 && span.StartsWith(RiffSignature) && span[8..12].SequenceEqual(WebPSignature));
    }

    private static bool SwapsSides(SKEncodedOrigin origin)
    {
        return origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
    }

    /// <summary>The smallest scale of the stored image that still covers every variant.</summary>
    private static float NeededScale(SKImageInfo info, bool swaps, IReadOnlyList<ImageVariant> variants)
    {
        var width = swaps ? info.Height : info.Width;
        var height = swaps ? info.Width : info.Height;
        var needed = 0f;
        foreach (var variant in variants)
        {
            var side = variant.Mode == ImageFitMode.Square ? Math.Min(width, height) : Math.Max(width, height);
            needed = Math.Max(needed, (float)variant.Size / side);
        }

        return Math.Min(1f, needed);
    }

    private static SKBitmap Decode(SKCodec codec, float scale)
    {
        var size = codec.Info.Size;
        for (var step = 1; step <= ScaleSteps; step++)
        {
            var candidate = codec.GetScaledDimensions((float)step / ScaleSteps);
            if (candidate.Width >= codec.Info.Width * scale && candidate.Height >= codec.Info.Height * scale)
            {
                size = candidate;
                break;
            }
        }

        var target = new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(target);
        var result = codec.GetPixels(target, bitmap.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            bitmap.Dispose();
            throw new ImageInvalidException($"The image cannot be decoded ({result}).");
        }

        return bitmap;
    }

    private static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin, bool swaps)
    {
        var width = swaps ? source.Height : source.Width;
        var height = swaps ? source.Width : source.Height;
        var oriented = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(oriented);
        canvas.SetMatrix(OrientationMatrix(origin, source.Width, source.Height));
        using var image = SKImage.FromBitmap(source);
        // A whole-pixel turn or flip: nearest sampling copies the pixels as they are.
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
        return oriented;
    }

    /// <summary>Maps the stored pixels (w by h) to the displayed ones, as EXIF orientations 1 to 8 describe.</summary>
    private static SKMatrix OrientationMatrix(SKEncodedOrigin origin, float w, float h)
    {
        return origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity,
        };
    }

    private static ProcessedImage Render(SKImage image, ImageVariant variant)
    {
        SKRect source;
        int width;
        int height;
        if (variant.Mode == ImageFitMode.Square)
        {
            var side = Math.Min(image.Width, image.Height);
            source = SKRect.Create((image.Width - side) / 2f, (image.Height - side) / 2f, side, side);
            width = height = Math.Min(side, variant.Size);
        }
        else
        {
            var ratio = Math.Min(1f, (float)variant.Size / Math.Max(image.Width, image.Height));
            source = SKRect.Create(0, 0, image.Width, image.Height);
            width = Math.Max(1, (int)Math.Round(image.Width * ratio));
            height = Math.Max(1, (int)Math.Round(image.Height * ratio));
        }

        using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        surface.Canvas.DrawImage(image, source, SKRect.Create(0, 0, width, height), new SKSamplingOptions(SKCubicResampler.Mitchell));
        using var snapshot = surface.Snapshot();
        using var webp = snapshot.Encode(SKEncodedImageFormat.Webp, WebPQuality);
        return new ProcessedImage(variant.Name, webp.ToArray(), width, height);
    }
}
