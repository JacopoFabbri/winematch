using WineMatch.Infra.Images;

namespace WineMatch.Api.Models.Photos;

/// <summary>
/// Personal and post photos: the gateway reduces them to WebP and stores them under keys with the photo (or post) id,
/// which never changes, so the files are cached forever.
/// </summary>
public sealed record PhotoLimits
{
    public const long MaxBytes = 15 * 1024 * 1024;
    public const string Full = "full";
    public const string Thumb = "thumb";

    private const int FullSide = 1600;
    private const int ThumbSide = 256;

    public static ImageProcessRequest ProfileVariants { get; } =
        new([new ImageVariant(Full, ImageFitMode.Fit, FullSide), new ImageVariant(Thumb, ImageFitMode.Square, ThumbSide)], ImageProcessRequest.DefaultMaxPixels);

    public static ImageProcessRequest PostVariants { get; } =
        new([new ImageVariant(Full, ImageFitMode.Fit, FullSide)], ImageProcessRequest.DefaultMaxPixels);

    public static string ProfileKey(Guid photoId, string variant)
    {
        return $"profile-photos/{photoId:N}/{variant}.webp";
    }

    public static string PostKey(Guid postId)
    {
        return $"post-photos/{postId:N}/{Full}.webp";
    }

    public static string EventKey(Guid eventId, Guid photoId)
    {
        return $"event-photos/{eventId:N}/{photoId:N}/{Full}.webp";
    }

    public static bool IsVariant(string variant)
    {
        return variant is Full or Thumb;
    }
}
