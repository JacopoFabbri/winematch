namespace WineMatch.Api.Models.V1;

public sealed record PostResult(
    Guid Id,
    PostUserResult Author,
    PostDrinkResult Drink,
    int? Vintage,
    int? Score,
    string? Text,
    PostPlaceResult? Place,
    IReadOnlyList<PostUserResult> Tagged,
    string PhotoUrl,
    int PhotoWidth,
    int PhotoHeight,
    int LikeCount,
    int CommentCount,
    bool LikedByMe,
    bool IsMine,
    DateTimeOffset CreatedAt);
