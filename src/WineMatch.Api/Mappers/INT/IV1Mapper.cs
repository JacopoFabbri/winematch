using System.Security.Claims;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Discovery;
using WineMatch.Api.Models.Places;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.INT;

/// <summary>Converts internal models and the session principal into the public v1 DTOs, and v1 requests into internal ones.</summary>
public interface IV1Mapper
{
    /// <summary>The session of <paramref name="user"/>, with only the WineMatch roles; anonymous when not signed in.</summary>
    CurrentUserResult ToCurrentUser(ClaimsPrincipal user, bool suspended);

    DrinkResult ToDrink(CatalogDrink drink);

    DrinkPageResult ToDrinkPage(CatalogDrinkPage page);

    CatalogLabelMatchRequest ToLabelMatchRequest(LabelMatchV1Request request);

    LabelMatchesResult ToLabelMatches(CatalogLabelMatchResult result);

    CatalogProposeRequest ToProposal(Guid id, string userId, ProposeDrinkV1Request request);

    /// <summary>Other users get the age only; the owner also the birth date, to edit it.</summary>
    ProfileResult ToProfile(ProfileDto profile, TasteCardSummaryDto card, bool isMe, DateOnly today);

    SaveProfileDto ToSaveProfile(SaveProfileV1Request request);

    PlaceResult ToPlace(Place place);

    TasteCardSummaryResult ToSummary(TasteCardSummaryDto summary);

    TasteEntryResult ToEntry(TasteEntryDto entry, CatalogDrink drink);

    /// <summary>Entries whose drink is missing from <paramref name="drinks"/> are left out.</summary>
    TasteCardPageResult ToCardPage(TasteCardPageDto page, IReadOnlyDictionary<Guid, CatalogDrink> drinks);

    AddTasteEntryDto ToAddEntry(AddTasteEntryV1Request request);

    TasteScoreDto ToScore(TasteScoreV1Request request);

    MoveTasteEntryDto ToMove(MoveTasteEntryV1Request request);

    TestAccountsDto ToTestAccounts(TestAccountsV1Request request);

    TestAccountsResult ToTestAccountsResult(TestAccountsResultDto result);

    /// <summary>Drinks missing from <paramref name="drinks"/> are left out of the top.</summary>
    IReadOnlyList<TopDrinkResult> ToTop(IReadOnlyList<RankedDrinkDto> top, IReadOnlyDictionary<Guid, CatalogDrink> drinks);

    PoolSettingsResult ToPoolSettings(PoolSettingsDto settings);

    SavePoolSettingsDto ToSavePoolSettings(SavePoolSettingsV1Request request);
}
