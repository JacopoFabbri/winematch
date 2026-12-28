namespace WineMatch.Api.Models.V1;

/// <summary>The <c>post</c> part (JSON) of the multipart request; the <c>photo</c> part is the image.</summary>
public sealed record CreatePostV1Request(
    Guid DrinkId,
    int? Vintage,
    int? Score,
    string? Text,
    PostPlaceResult? Place,
    IReadOnlyList<string>? TaggedUserIds);
