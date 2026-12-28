namespace WineMatch.Social.Models;

/// <summary>The gateway has stored the photo under <see cref="Id"/>; the create is idempotent on it.</summary>
public sealed record CreatePostRequest(
    Guid Id,
    Guid DrinkId,
    int? Vintage,
    int? Score,
    string? Text,
    PostPlace? Place,
    IReadOnlyList<string>? TaggedUserIds,
    int PhotoWidth,
    int PhotoHeight);
