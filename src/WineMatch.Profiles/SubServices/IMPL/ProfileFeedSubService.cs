using Microsoft.AspNetCore.Http;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class ProfileFeedSubService : IProfileFeedSubService
{
    private readonly IProfileRepository _profiles;
    private readonly ITasteCardRepository _card;

    public ProfileFeedSubService(IProfileRepository profiles, ITasteCardRepository card)
    {
        _profiles = profiles;
        _card = card;
    }

    public async Task<DiscoverySnapshot> GetSnapshotAsync(string userId, CancellationToken ct)
    {
        var profile = await _profiles.GetAsync(userId, ct)
            ?? throw new WineMatchException(ErrorCodes.ProfileNotFound, $"User {userId} has no profile.", StatusCodes.Status404NotFound);
        var entries = await _card.ListRankedAsync([userId], null, ct);
        return DiscoverySnapshot.From(profile, entries);
    }

    public async Task<DiscoverySnapshotPage> ListChangesAsync(ChangesRequest request, CancellationToken ct)
    {
        var profiles = await _profiles.ListChangedAfterAsync(request.AfterChangedAt, request.AfterUserId, request.Limit, ct);
        var entries = await _card.ListRankedAsync(profiles.ConvertAll(UserIdOf), null, ct);
        var byUser = entries.ToLookup(EntryUserIdOf);
        List<DiscoverySnapshot> items = [];
        foreach (var profile in profiles)
        {
            items.Add(DiscoverySnapshot.From(profile, [.. byUser[profile.UserId]]));
        }

        return new DiscoverySnapshotPage(items);
    }

    public async Task<IReadOnlyList<ProfileCard>> GetCardsAsync(ProfileCardsRequest request, CancellationToken ct)
    {
        var perCategory = Validate(request);
        var ids = request.UserIds.Distinct(StringComparer.Ordinal).ToList();
        var profiles = (await _profiles.ListAsync(ids, ct)).ToDictionary(UserIdOf, StringComparer.Ordinal);
        var top = (await _card.ListRankedAsync(ids, perCategory, ct)).ToLookup(EntryUserIdOf);
        var counts = (await _card.CountAsync(ids, ct)).ToLookup(CountUserIdOf);

        List<ProfileCard> cards = [];
        foreach (var id in ids)
        {
            if (!profiles.TryGetValue(id, out var profile))
            {
                continue;
            }

            cards.Add(new ProfileCard(profile.ToView(), SummaryOf(counts[id]), [.. top[id]]));
        }

        return cards;
    }

    private static int Validate(ProfileCardsRequest request)
    {
        var perCategory = request.PerCategory ?? ProfileCardsRequest.DefaultPerCategory;
        List<FieldProblem> problems = [];
        if (request.UserIds.Count > ProfileCardsRequest.MaxUsers)
        {
            problems.Add(FieldProblem.Create("userIds", FieldErrorCodes.TooLong));
        }

        if (perCategory is < 1 or > ProfileCardsRequest.MaxPerCategory)
        {
            problems.Add(FieldProblem.Create("perCategory", FieldErrorCodes.OutOfRange));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The card request has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        return perCategory;
    }

    private static TasteCardSummary SummaryOf(IEnumerable<UserCategoryCount> counts)
    {
        int wine = 0, beer = 0, amaro = 0;
        foreach (var count in counts)
        {
            switch (count.Category)
            {
                case DrinkCategory.Wine:
                    wine = count.Count;
                    break;
                case DrinkCategory.Beer:
                    beer = count.Count;
                    break;
                case DrinkCategory.Amaro:
                    amaro = count.Count;
                    break;
            }
        }

        return new TasteCardSummary(wine, beer, amaro);
    }

    private static string UserIdOf(Profile profile)
    {
        return profile.UserId;
    }

    private static string EntryUserIdOf(RankedDrink entry)
    {
        return entry.UserId;
    }

    private static string CountUserIdOf(UserCategoryCount count)
    {
        return count.UserId;
    }
}
