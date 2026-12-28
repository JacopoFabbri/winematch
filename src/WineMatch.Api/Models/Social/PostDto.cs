using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.Social;

public sealed record PostDto(
    Guid Id,
    string AuthorId,
    Guid DrinkId,
    DrinkCategory DrinkCategory,
    string DrinkName,
    string? DrinkProducer,
    int? Vintage,
    int? Score,
    string? Text,
    PostPlaceDto? Place,
    IReadOnlyList<string> TaggedUserIds,
    int PhotoWidth,
    int PhotoHeight,
    int LikeCount,
    int CommentCount,
    bool LikedByViewer,
    DateTimeOffset CreatedAt);
