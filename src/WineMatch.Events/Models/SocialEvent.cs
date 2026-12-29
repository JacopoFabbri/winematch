namespace WineMatch.Events.Models;

/// <summary>
/// An event organized by a user. Named <c>SocialEvent</c> because <c>Event</c> is a keyword of other .NET languages.
/// The photos are in the gateway's file storage; <see cref="ActiveUntil"/> (the end, or the start without one) is
/// what "upcoming" means in every list.
/// </summary>
public sealed record SocialEvent
{
    public const int UserIdMaxLength = 128;
    public const int TitleMaxLength = 120;
    public const int DescriptionMaxLength = 4000;
    public const int NameMaxLength = 200;
    public const int OsmIdMaxLength = 64;
    public const int UrlMaxLength = 500;
    public const int MaxPhotos = 6;
    public const int MaxPhotoSide = 10_000;

    public required Guid Id { get; init; }

    public required string OrganizerId { get; init; }

    public required string Title { get; init; }

    public string? Description { get; init; }

    public required DateTimeOffset StartsAt { get; init; }

    public DateTimeOffset? EndsAt { get; init; }

    public required DateTimeOffset ActiveUntil { get; init; }

    public required EventVisibility Visibility { get; init; }

    public required string CityOsmId { get; init; }

    public required string CityName { get; init; }

    public required string CountryCode { get; init; }

    public string? PlaceId { get; init; }

    public string? PlaceName { get; init; }

    public string? PlaceCity { get; init; }

    public string? PlaceCountryCode { get; init; }

    public double? PlaceLatitude { get; init; }

    public double? PlaceLongitude { get; init; }

    public required bool AnswersEnabled { get; init; }

    public required bool GuestListVisible { get; init; }

    public required bool GuestsCanInvite { get; init; }

    public required bool GroupChat { get; init; }

    public string? SourceUrl { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    public EventPlace? Place
    {
        get
        {
            if (PlaceId is null || PlaceName is null || PlaceLatitude is null || PlaceLongitude is null)
            {
                return null;
            }

            return new EventPlace(PlaceId, PlaceName, PlaceCity, PlaceCountryCode, PlaceLatitude.Value, PlaceLongitude.Value);
        }
    }

    public EventCity City
    {
        get
        {
            return new EventCity(CityOsmId, CityName, CountryCode);
        }
    }

    public EventOptions Options
    {
        get
        {
            return new EventOptions(AnswersEnabled, GuestListVisible, GuestsCanInvite, GroupChat);
        }
    }

    public bool IsPublic
    {
        get
        {
            return Visibility == EventVisibility.Public;
        }
    }

    public static SocialEvent Create(string organizerId, EventDraft draft, DateTimeOffset now)
    {
        return new()
        {
            Id = draft.Id,
            OrganizerId = organizerId,
            Title = draft.Title,
            Description = draft.Description,
            StartsAt = draft.StartsAt,
            EndsAt = draft.EndsAt,
            ActiveUntil = draft.EndsAt ?? draft.StartsAt,
            Visibility = draft.Visibility,
            CityOsmId = draft.City.OsmId,
            CityName = draft.City.Name,
            CountryCode = draft.City.CountryCode,
            PlaceId = draft.Place?.Id,
            PlaceName = draft.Place?.Name,
            PlaceCity = draft.Place?.City,
            PlaceCountryCode = draft.Place?.CountryCode,
            PlaceLatitude = draft.Place?.Latitude,
            PlaceLongitude = draft.Place?.Longitude,
            AnswersEnabled = draft.Options.Answers,
            GuestListVisible = draft.Options.GuestListVisible,
            GuestsCanInvite = draft.Options.GuestsCanInvite,
            GroupChat = draft.Options.GroupChat,
            SourceUrl = draft.SourceUrl,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public bool IsOrganizer(string userId)
    {
        return string.Equals(OrganizerId, userId, StringComparison.Ordinal);
    }
}
