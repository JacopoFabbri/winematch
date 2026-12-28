namespace WineMatch.Infra.Images;

/// <summary>A WebP output of <see cref="ImageVariant"/>.</summary>
public sealed record ProcessedImage(string Name, byte[] WebP, int Width, int Height)
{
    public const string ContentType = "image/webp";
}
