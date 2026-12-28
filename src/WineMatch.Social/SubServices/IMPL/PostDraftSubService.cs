using WineMatch.ServiceDefaults.Errors;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Models;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed class PostDraftSubService : IPostDraftSubService
{
    private const int CountryCodeLength = 2;
    private const double MaxLatitude = 90;
    private const double MaxLongitude = 180;

    private readonly IProfilesClient _profiles;
    private readonly ICatalogClient _catalog;

    public PostDraftSubService(IProfilesClient profiles, ICatalogClient catalog)
    {
        _profiles = profiles;
        _catalog = catalog;
    }

    public async Task<PostDraft> ValidateAsync(string authorId, CreatePostRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var problems = new List<FieldProblem>();
        if (request.Id == Guid.Empty)
        {
            problems.Add(FieldProblem.Create("id", FieldErrorCodes.Required));
        }

        if (request.DrinkId == Guid.Empty)
        {
            problems.Add(FieldProblem.Create("drinkId", FieldErrorCodes.Required));
        }

        if (request.Vintage is { } vintage && (vintage < Post.MinVintage || vintage > now.Year + 1))
        {
            problems.Add(FieldProblem.Create("vintage", FieldErrorCodes.OutOfRange));
        }

        if (request.Score is { } score && (score < Post.MinScore || score > Post.MaxScore))
        {
            problems.Add(FieldProblem.Create("score", FieldErrorCodes.OutOfRange));
        }

        var text = Clean(request.Text);
        if (text is { Length: > Post.TextMaxLength })
        {
            problems.Add(FieldProblem.Create("text", FieldErrorCodes.TooLong));
        }

        var place = CleanPlace(request.Place, problems);
        if (!IsSide(request.PhotoWidth) || !IsSide(request.PhotoHeight))
        {
            problems.Add(FieldProblem.Create("photo", FieldErrorCodes.OutOfRange));
        }

        var tags = (request.TaggedUserIds ?? []).Distinct(StringComparer.Ordinal).ToList();
        if (tags.Count > Post.MaxTags)
        {
            problems.Add(FieldProblem.Create("taggedUserIds", FieldErrorCodes.TooLong));
        }
        else if (tags.Count > 0 && !await AreMutualAsync(authorId, tags, ct))
        {
            problems.Add(FieldProblem.Create("taggedUserIds", FieldErrorCodes.NotMutual));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The post has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        return new PostDraft(request.Id, request.DrinkId, request.Vintage, request.Score, text, place, tags, request.PhotoWidth, request.PhotoHeight);
    }

    public async Task<DrinkRef> RequireApprovedDrinkAsync(Guid drinkId, CancellationToken ct)
    {
        var drink = await _catalog.GetDrinkAsync(drinkId, ct);
        if (!drink.IsApproved)
        {
            throw new WineMatchException(ErrorCodes.DrinkNotApproved, $"Drink {drinkId} is {drink.Status}.", StatusCodes.Status409Conflict);
        }

        return drink;
    }

    private async Task<bool> AreMutualAsync(string authorId, IReadOnlyList<string> tags, CancellationToken ct)
    {
        var mutuals = await _profiles.ListMutualsAsync(authorId, ct);
        var ids = mutuals.Select(UserIdOf).ToHashSet(StringComparer.Ordinal);
        return tags.All(ids.Contains);
    }

    private static PostPlace? CleanPlace(PostPlace? place, List<FieldProblem> problems)
    {
        if (place is null)
        {
            return null;
        }

        var id = Clean(place.Id);
        var name = Clean(place.Name);
        var city = Clean(place.City);
        var country = Clean(place.CountryCode)?.ToUpperInvariant();
        var valid = id is { Length: <= Post.PlaceIdMaxLength }
            && name is { Length: <= Post.NameMaxLength }
            && city is null or { Length: <= Post.NameMaxLength }
            && country is null or { Length: CountryCodeLength }
            && Math.Abs(place.Latitude) <= MaxLatitude
            && Math.Abs(place.Longitude) <= MaxLongitude;
        if (!valid)
        {
            problems.Add(FieldProblem.Create("place", FieldErrorCodes.InvalidFormat));
            return null;
        }

        return new PostPlace(id!, name!, city, country, place.Latitude, place.Longitude);
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static bool IsSide(int value)
    {
        return value is >= 1 and <= Post.MaxPhotoSide;
    }

    private static string UserIdOf(UserRef user)
    {
        return user.UserId;
    }
}
