using WineMatch.Infra.Images;

namespace WineMatch.Api.Models.Photos;

/// <summary>
/// Personal, post and label photos: the gateway reduces them to WebP and stores them under keys with the photo (or post) id,
/// which never changes, so the files are cached forever.
/// </summary>
public sealed record PhotoLimits
{
    public const long MaxBytes = 15 * 1024 * 1024;
    public const string Full = "full";
    public const string Thumb = "thumb";

    private const int FullSide = 1600;
    private const int ThumbSide = 256;
    private const int LabelSide = 800;

    public static ImageProcessRequest ProfileVariants { get; } =
        new([new ImageVariant(Full, ImageFitMode.Fit, FullSide), new ImageVariant(Thumb, ImageFitMode.Square, ThumbSide)], ImageProcessRequest.DefaultMaxPixels);

    /// <summary>Labels are tall: the full photo keeps its shape, the thumbnail is the square of an avatar.</summary>
    public static ImageProcessRequest LabelVariants { get; } =
        new([new ImageVariant(Full, ImageFitMode.Fit, LabelSide), new ImageVariant(Thumb, ImageFitMode.Square, ThumbSide)], ImageProcessRequest.DefaultMaxPixels);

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

    public static string LabelKey(Guid drinkId, Guid imageId, string variant)
    {
        return $"label-photos/{drinkId:N}/{imageId:N}/{variant}.webp";
    }

    public static IReadOnlyList<string> LabelKeys(Guid drinkId, Guid imageId)
    {
        return [LabelKey(drinkId, imageId, Full), LabelKey(drinkId, imageId, Thumb)];
    }

    public static bool IsVariant(string variant)
    {
        return variant is Full or Thumb;
    }
}
