using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Profiles;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>Profiles in memory; the card is a plain list per user, appended in order.</summary>
public sealed class FakeProfilesClient : IProfilesClient
{
    private readonly Dictionary<string, ProfileDto> _profiles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<TasteEntryDto>> _cards = new(StringComparer.Ordinal);

    public void AddProfile(ProfileDto profile)
    {
        lock (_profiles)
        {
            _profiles[profile.UserId] = profile;
        }
    }

    public void AddEntry(string userId, TasteEntryDto entry)
    {
        lock (_profiles)
        {
            Card(userId).Add(entry);
        }
    }

    public Task<ProfileDto> GetAsync(string userId, CancellationToken ct)
    {
        lock (_profiles)
        {
            if (_profiles.TryGetValue(userId, out var profile))
            {
                return Task.FromResult(profile);
            }
        }

        throw new WineMatchException(ErrorCodes.ProfileNotFound, "missing", StatusCodes.Status404NotFound);
    }

    public Task<ProfileDto> SaveAsync(string userId, SaveProfileDto request, CancellationToken ct)
    {
        var profile = new ProfileDto(userId, request.DisplayName!, request.BirthDate!.Value, request.Gender, request.City!, request.Bio, DateTimeOffset.UtcNow);
        AddProfile(profile);
        return Task.FromResult(profile);
    }

    public Task<TasteCardPageDto> ListCardAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_profiles)
        {
            var items = Card(userId).Where(e => e.Category == category).ToList();
            return Task.FromResult(new TasteCardPageDto(items, 1, 20, items.Count));
        }
    }

    public Task<TasteCardSummaryDto> SummaryAsync(string userId, CancellationToken ct)
    {
        lock (_profiles)
        {
            var card = Card(userId);
            return Task.FromResult(new TasteCardSummaryDto(
                card.Count(e => e.Category == DrinkCategory.Wine),
                card.Count(e => e.Category == DrinkCategory.Beer),
                card.Count(e => e.Category == DrinkCategory.Amaro)));
        }
    }

    public Task<TasteEntryDto> GetEntryAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        lock (_profiles)
        {
            var entry = Card(userId).Find(e => e.DrinkId == drinkId);
            if (entry is not null)
            {
                return Task.FromResult(entry);
            }
        }

        throw new WineMatchException(ErrorCodes.TasteEntryNotFound, "missing", StatusCodes.Status404NotFound);
    }

    public Task<TasteEntryDto> AddEntryAsync(string userId, AddTasteEntryDto request, CancellationToken ct)
    {
        lock (_profiles)
        {
            var entry = new TasteEntryDto(request.DrinkId, DrinkCategory.Wine, Card(userId).Count + 1, request.Score, request.Note, []);
            Card(userId).Add(entry);
            return Task.FromResult(entry);
        }
    }

    public Task<TasteEntryDto> UpdateEntryAsync(string userId, Guid drinkId, TasteScoreDto request, CancellationToken ct)
    {
        return GetEntryAsync(userId, drinkId, ct);
    }

    public Task<TasteEntryDto> MoveEntryAsync(string userId, Guid drinkId, MoveTasteEntryDto request, CancellationToken ct)
    {
        return GetEntryAsync(userId, drinkId, ct);
    }

    public Task RemoveEntryAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        lock (_profiles)
        {
            Card(userId).RemoveAll(e => e.DrinkId == drinkId);
        }

        return Task.CompletedTask;
    }

    public Task<TasteEntryDto> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScoreDto request, CancellationToken ct)
    {
        return GetEntryAsync(userId, drinkId, ct);
    }

    public Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task<TestAccountsResultDto> SeedTestAccountsAsync(TestAccountsDto request, CancellationToken ct)
    {
        return Task.FromResult(new TestAccountsResultDto(2, 0, 0));
    }

    public Task<IReadOnlyList<ProfileCardDto>> GetCardsAsync(ProfileCardsDto request, CancellationToken ct)
    {
        lock (_profiles)
        {
            List<ProfileCardDto> cards = [];
            foreach (var id in request.UserIds)
            {
                if (!_profiles.TryGetValue(id, out var profile))
                {
                    continue;
                }

                var card = Card(id);
                var top = card
                    .Where(e => e.Position <= (request.PerCategory ?? 5))
                    .Select(e => new RankedDrinkDto(id, e.DrinkId, e.Category, e.Position, e.Score))
                    .ToList();
                var counts = new TasteCardSummaryDto(
                    card.Count(e => e.Category == DrinkCategory.Wine),
                    card.Count(e => e.Category == DrinkCategory.Beer),
                    card.Count(e => e.Category == DrinkCategory.Amaro));
                cards.Add(new ProfileCardDto(profile, counts, top));
            }

            return Task.FromResult<IReadOnlyList<ProfileCardDto>>(cards);
        }
    }

    private List<TasteEntryDto> Card(string userId)
    {
        if (!_cards.TryGetValue(userId, out var card))
        {
            card = [];
            _cards[userId] = card;
        }

        return card;
    }
}
