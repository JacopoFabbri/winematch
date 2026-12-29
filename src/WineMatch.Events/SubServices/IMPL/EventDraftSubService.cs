using WineMatch.Events.Models;
using WineMatch.Events.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Events.SubServices.IMPL;

public sealed class EventDraftSubService : IEventDraftSubService
{
    private const int CountryCodeLength = 2;
    private const double MaxLatitude = 90;
    private const double MaxLongitude = 180;

    /// <summary>An event that started a little ago can still be created (it is going on).</summary>
    private static readonly TimeSpan PastTolerance = TimeSpan.FromHours(12);
    private static readonly TimeSpan MaxAhead = TimeSpan.FromDays(2 * 365);
    private static readonly TimeSpan MaxDuration = TimeSpan.FromDays(31);

    public EventDraft Validate(SaveEventRequest request, SocialEvent? existing, DateTimeOffset now)
    {
        var problems = new List<FieldProblem>();
        if (request.Id == Guid.Empty)
        {
            problems.Add(FieldProblem.Create("id", FieldErrorCodes.Required));
        }

        var title = Clean(request.Title);
        if (title is null)
        {
            problems.Add(FieldProblem.Create("title", FieldErrorCodes.Required));
        }
        else if (title.Length > SocialEvent.TitleMaxLength)
        {
            problems.Add(FieldProblem.Create("title", FieldErrorCodes.TooLong));
        }

        var description = Clean(request.Description);
        if (description is { Length: > SocialEvent.DescriptionMaxLength })
        {
            problems.Add(FieldProblem.Create("description", FieldErrorCodes.TooLong));
        }

        var startsAt = request.StartsAt.ToUniversalTime();
        var unchangedStart = existing is not null && existing.StartsAt == startsAt;
        if (request.StartsAt == default || (!unchangedStart && (startsAt < now - PastTolerance || startsAt > now + MaxAhead)))
        {
            problems.Add(FieldProblem.Create("startsAt", FieldErrorCodes.OutOfRange));
        }

        var endsAt = request.EndsAt?.ToUniversalTime();
        if (endsAt is { } end && (end < startsAt || end > startsAt + MaxDuration))
        {
            problems.Add(FieldProblem.Create("endsAt", FieldErrorCodes.OutOfRange));
        }

        if (!Enum.TryParse<EventVisibility>(request.Visibility, ignoreCase: false, out var visibility) || !Enum.IsDefined(visibility))
        {
            problems.Add(FieldProblem.Create("visibility", FieldErrorCodes.InvalidFormat));
        }

        var city = CleanCity(request.City, problems);
        var place = CleanPlace(request.Place, problems);
        var sourceUrl = Clean(request.SourceUrl);
        if (sourceUrl is not null && (sourceUrl.Length > SocialEvent.UrlMaxLength || !Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
        {
            problems.Add(FieldProblem.Create("sourceUrl", FieldErrorCodes.InvalidFormat));
        }

        var photos = request.Photos ?? [];
        if (existing is null)
        {
            CheckPhotos(photos, problems);
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The event has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        return new EventDraft(request.Id, title!, description, startsAt, endsAt, visibility, city!, place, request.Options ?? EventOptions.None, sourceUrl, photos);
    }

    private static void CheckPhotos(IReadOnlyList<EventPhotoRef> photos, List<FieldProblem> problems)
    {
        if (photos.Count == 0)
        {
            problems.Add(FieldProblem.Create("photos", FieldErrorCodes.Required));
            return;
        }

        if (photos.Count > SocialEvent.MaxPhotos)
        {
            problems.Add(FieldProblem.Create("photos", FieldErrorCodes.TooLong));
            return;
        }

        var ids = new HashSet<Guid>();
        foreach (var photo in photos)
        {
            if (photo.PhotoId == Guid.Empty || !ids.Add(photo.PhotoId) || !IsSide(photo.Width) || !IsSide(photo.Height))
            {
                problems.Add(FieldProblem.Create("photos", FieldErrorCodes.InvalidFormat));
                return;
            }
        }
    }

    private static EventCity? CleanCity(EventCity? city, List<FieldProblem> problems)
    {
        if (city is null)
        {
            problems.Add(FieldProblem.Create("city", FieldErrorCodes.Required));
            return null;
        }

        var id = Clean(city.OsmId);
        var name = Clean(city.Name);
        var country = Clean(city.CountryCode)?.ToUpperInvariant();
        if (id is not { Length: <= SocialEvent.OsmIdMaxLength } || name is not { Length: <= SocialEvent.NameMaxLength } || country is not { Length: CountryCodeLength })
        {
            problems.Add(FieldProblem.Create("city", FieldErrorCodes.InvalidFormat));
            return null;
        }

        return new EventCity(id, name, country);
    }

    private static EventPlace? CleanPlace(EventPlace? place, List<FieldProblem> problems)
    {
        if (place is null)
        {
            return null;
        }

        var id = Clean(place.Id);
        var name = Clean(place.Name);
        var city = Clean(place.City);
        var country = Clean(place.CountryCode)?.ToUpperInvariant();
        var valid = id is { Length: <= SocialEvent.OsmIdMaxLength }
            && name is { Length: <= SocialEvent.NameMaxLength }
            && city is null or { Length: <= SocialEvent.NameMaxLength }
            && country is null or { Length: CountryCodeLength }
            && Math.Abs(place.Latitude) <= MaxLatitude
            && Math.Abs(place.Longitude) <= MaxLongitude;
        if (!valid)
        {
            problems.Add(FieldProblem.Create("place", FieldErrorCodes.InvalidFormat));
            return null;
        }

        return new EventPlace(id!, name!, city, country, place.Latitude, place.Longitude);
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static bool IsSide(int value)
    {
        return value is >= 1 and <= SocialEvent.MaxPhotoSide;
    }
}
