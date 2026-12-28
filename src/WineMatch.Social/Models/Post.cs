using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Social.Models;

/// <summary>
/// A tasting post. The drink is a snapshot of the catalog at the time of the post (a later rename does not change what
/// the author wrote about). The photo is in the gateway's file storage under the post id.
/// </summary>
public sealed record Post
{
    public const int TextMaxLength = 2000;
    public const int MaxTags = 10;
    public const int MinVintage = 1800;
    public const int MinScore = 1;
    public const int MaxScore = 100;
    public const int MaxPhotoSide = 10_000;
    public const int UserIdMaxLength = 128;
    public const int NameMaxLength = 200;
    public const int PlaceIdMaxLength = 64;

    public required Guid Id { get; init; }

    public required string AuthorId { get; init; }

    public required Guid DrinkId { get; init; }

    public required DrinkCategory DrinkCategory { get; init; }

    public required string DrinkName { get; init; }

    public string? DrinkProducer { get; init; }

    public int? Vintage { get; init; }

    public int? Score { get; init; }

    public string? Text { get; init; }

    public string? PlaceId { get; init; }

    public string? PlaceName { get; init; }

    public string? PlaceCity { get; init; }

    public string? PlaceCountryCode { get; init; }

    public double? PlaceLatitude { get; init; }

    public double? PlaceLongitude { get; init; }

    public required int PhotoWidth { get; init; }

    public required int PhotoHeight { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public PostPlace? Place
    {
        get
        {
            if (PlaceId is null || PlaceName is null || PlaceLatitude is null || PlaceLongitude is null)
            {
                return null;
            }

            return new PostPlace(PlaceId, PlaceName, PlaceCity, PlaceCountryCode, PlaceLatitude.Value, PlaceLongitude.Value);
        }
    }

    public static Post Create(string authorId, PostDraft draft, DrinkRef drink, DateTimeOffset now)
    {
        return new()
        {
            Id = draft.Id,
            AuthorId = authorId,
            DrinkId = drink.Id,
            DrinkCategory = drink.Category,
            DrinkName = drink.Name,
            DrinkProducer = drink.Producer,
            Vintage = draft.Vintage,
            Score = draft.Score,
            Text = draft.Text,
            PlaceId = draft.Place?.Id,
            PlaceName = draft.Place?.Name,
            PlaceCity = draft.Place?.City,
            PlaceCountryCode = draft.Place?.CountryCode,
            PlaceLatitude = draft.Place?.Latitude,
            PlaceLongitude = draft.Place?.Longitude,
            PhotoWidth = draft.PhotoWidth,
            PhotoHeight = draft.PhotoHeight,
            CreatedAt = now,
        };
    }
}
