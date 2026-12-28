namespace WineMatch.Infra.Images;

/// <summary>
/// The variants to make and the pixel limit read from the header before decoding: an image that declares more pixels
/// is refused without allocating it (decompression bombs).
/// </summary>
public sealed record ImageProcessRequest(IReadOnlyList<ImageVariant> Variants, long MaxPixels)
{
    public const long DefaultMaxPixels = 50_000_000;
}
