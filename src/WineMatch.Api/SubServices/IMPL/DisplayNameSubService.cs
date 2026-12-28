using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class DisplayNameSubService : IDisplayNameSubService
{
    /// <summary>The batch limit of Profiles.</summary>
    private const int BatchSize = 50;

    /// <summary>Profiles always sends some drinks with a card; one per category is the least.</summary>
    private const int DrinksPerCategory = 1;

    private readonly IProfilesClient _profiles;

    public DisplayNameSubService(IProfilesClient profiles)
    {
        _profiles = profiles;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetAsync(IReadOnlyCollection<string> userIds, CancellationToken ct)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var batch in userIds.Distinct(StringComparer.Ordinal).Chunk(BatchSize))
        {
            var cards = await _profiles.GetCardsAsync(new ProfileCardsDto(batch, DrinksPerCategory), ct);
            foreach (var card in cards)
            {
                names[card.Profile.UserId] = card.Profile.DisplayName;
            }
        }

        return names;
    }
}
