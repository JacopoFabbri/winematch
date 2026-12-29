using System.Security.Claims;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Discovery;
using WineMatch.Api.Models.Places;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Models;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Mappers.IMPL;

public sealed class V1Mapper : IV1Mapper
{
    public CurrentUserResult ToCurrentUser(ClaimsPrincipal user, bool suspended)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return CurrentUserResult.Anonymous;
        }

        return new CurrentUserResult(
            Authenticated: true,
            HasAccess: !suspended && WineMatchRoles.Access.Any(user.IsInRole),
            UserId: user.FindFirstValue(WineMatchClaims.Subject),
            Username: user.FindFirstValue(WineMatchClaims.PreferredUsername),
            DisplayName: user.FindFirstValue(WineMatchClaims.Name),
            Email: user.FindFirstValue(WineMatchClaims.Email),
            Roles: user.FindAll(WineMatchClaims.Roles).Select(ValueOf).Where(IsApplicationRole).Order(StringComparer.Ordinal).ToList(),
            Suspended: suspended);
    }

    public DrinkResult ToDrink(CatalogDrink drink)
    {
        return new DrinkResult(drink.Id, drink.Category, drink.Name, drink.Producer, drink.Style, drink.Country, drink.Region, drink.Abv, drink.Status, drink.Listed, drink.Source, ToDrinkImage(drink));
    }

    /// <summary>The image id is in the URL, so a new photo has a new URL and the files are cached forever.</summary>
    private static DrinkImageResult? ToDrinkImage(CatalogDrink drink)
    {
        if (drink.ImageId is not { } imageId)
        {
            return null;
        }

        var prefix = $"/api/v1/drinks/{drink.Id:D}/labels/{imageId:D}/";
        return new DrinkImageResult(prefix + PhotoLimits.Full, prefix + PhotoLimits.Thumb, drink.ImageCredit, drink.ImageLicense, drink.ImagePage);
    }

    public DrinkPageResult ToDrinkPage(CatalogDrinkPage page)
    {
        return new DrinkPageResult(page.Items.Select(ToDrink).ToList(), page.Page, page.PageSize, page.Total);
    }

    public CatalogLabelMatchRequest ToLabelMatchRequest(LabelMatchV1Request request)
    {
        return new CatalogLabelMatchRequest(request.Text, request.Category);
    }

    public LabelMatchesResult ToLabelMatches(CatalogLabelMatchResult result)
    {
        return new LabelMatchesResult(result.Items.Select(ToLabelMatch).ToList(), result.Vintage, result.Abv);
    }

    public CatalogProposeRequest ToProposal(Guid id, string userId, ProposeDrinkV1Request request)
    {
        return new CatalogProposeRequest(id, userId, request.Category, request.Name, request.Producer, request.Style, request.Country, request.Region, request.Abv);
    }

    public ProfileResult ToProfile(ProfileDto profile, TasteCardSummaryDto card, bool isMe, DateOnly today)
    {
        return new ProfileResult(
            profile.UserId,
            profile.DisplayName,
            new BirthDate(profile.BirthDate).AgeOn(today),
            isMe ? profile.BirthDate : null,
            profile.Gender,
            ToCity(profile.City),
            profile.Bio,
            isMe,
            ToSummary(card));
    }

    public SaveProfileDto ToSaveProfile(SaveProfileV1Request request)
    {
        var city = request.City is { } c ? new ProfileCity(c.OsmId, c.Name, c.Region, c.CountryCode, c.Latitude, c.Longitude) : null;
        return new SaveProfileDto(request.DisplayName, request.BirthDate, request.Gender, city, request.Bio);
    }

    public PlaceResult ToPlace(Place place)
    {
        return new PlaceResult(new CityResult(place.OsmId, place.Name, place.Region, place.CountryCode, place.Latitude, place.Longitude), place.Country);
    }

    public TasteCardSummaryResult ToSummary(TasteCardSummaryDto summary)
    {
        return new TasteCardSummaryResult(summary.Wine, summary.Beer, summary.Amaro);
    }

    public TasteEntryResult ToEntry(TasteEntryDto entry, CatalogDrink drink)
    {
        return new TasteEntryResult(ToDrink(drink), entry.Position, entry.Score, entry.Note, entry.Vintages.Select(ToVintage).ToList());
    }

    public TasteCardPageResult ToCardPage(TasteCardPageDto page, IReadOnlyDictionary<Guid, CatalogDrink> drinks)
    {
        var items = new List<TasteEntryResult>(page.Items.Count);
        foreach (var entry in page.Items)
        {
            if (drinks.TryGetValue(entry.DrinkId, out var drink))
            {
                items.Add(ToEntry(entry, drink));
            }
        }

        return new TasteCardPageResult(items, page.Page, page.PageSize, page.Total);
    }

    public AddTasteEntryDto ToAddEntry(AddTasteEntryV1Request request)
    {
        return new AddTasteEntryDto(request.DrinkId, request.Score, request.Note, request.Position);
    }

    public TasteScoreDto ToScore(TasteScoreV1Request request)
    {
        return new TasteScoreDto(request.Score, request.Note);
    }

    public MoveTasteEntryDto ToMove(MoveTasteEntryV1Request request)
    {
        return new MoveTasteEntryDto(request.Position);
    }

    public TestAccountsDto ToTestAccounts(TestAccountsV1Request request)
    {
        return new TestAccountsDto(request.ProvaUserId, request.Prova2UserId);
    }

    public TestAccountsResult ToTestAccountsResult(TestAccountsResultDto result)
    {
        return new TestAccountsResult(result.Profiles, result.Entries, result.Vintages);
    }

    public IReadOnlyList<TopDrinkResult> ToTop(IReadOnlyList<RankedDrinkDto> top, IReadOnlyDictionary<Guid, CatalogDrink> drinks)
    {
        List<TopDrinkResult> result = [];
        foreach (var entry in top)
        {
            if (drinks.TryGetValue(entry.DrinkId, out var drink))
            {
                result.Add(new TopDrinkResult(ToDrink(drink), entry.Position, entry.Score));
            }
        }

        return result;
    }

    public PoolSettingsResult ToPoolSettings(PoolSettingsDto settings)
    {
        return new PoolSettingsResult(
            settings.CountryCode, settings.CityOsmId, settings.CityName, settings.MinAge, settings.MaxAge, settings.Genders, settings.SimilarPercent, settings.IsDefault);
    }

    public SavePoolSettingsDto ToSavePoolSettings(SavePoolSettingsV1Request request)
    {
        return new SavePoolSettingsDto(
            request.CountryCode, request.CityOsmId, request.CityName, request.MinAge, request.MaxAge, request.Genders, request.SimilarPercent);
    }

    private LabelMatchItemResult ToLabelMatch(CatalogLabelMatch match)
    {
        return new LabelMatchItemResult(ToDrink(match.Drink), match.Score);
    }

    private static CityResult ToCity(ProfileCity city)
    {
        return new CityResult(city.OsmId, city.Name, city.Region, city.CountryCode, city.Latitude, city.Longitude);
    }

    private static VintageResult ToVintage(VintageDto vintage)
    {
        return new VintageResult(vintage.Year, vintage.Score, vintage.Note);
    }

    private static string ValueOf(Claim claim)
    {
        return claim.Value;
    }

    /// <summary>Keycloak also sends its own roles (offline_access, default-roles-*): the frontend only needs ours.</summary>
    private static bool IsApplicationRole(string role)
    {
        return WineMatchRoles.Access.Contains(role);
    }
}
