namespace WineMatch.Api.Models.Social;

public sealed record CreatePostDto(
    Guid Id,
    Guid DrinkId,
    int? Vintage,
    int? Score,
    string? Text,
    PostPlaceDto? Place,
    IReadOnlyList<string>? TaggedUserIds,
    int PhotoWidth,
    int PhotoHeight);
