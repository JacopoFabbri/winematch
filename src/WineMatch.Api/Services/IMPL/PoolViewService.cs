using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Discovery;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Services.IMPL;

public sealed class PoolViewService : IPoolViewService
{
    /// <summary>Drinks shown per category on a card; the whole ranking is on the profile page.</summary>
    internal const int TopPerCategory = 3;

    /// <summary>The batch limit of the Catalog.</summary>
    private const int CatalogBatchSize = 100;

    private readonly IDiscoveryClient _discovery;
    private readonly IProfilesClient _profiles;
    private readonly ICatalogClient _catalog;
    private readonly IV1Mapper _mapper;
    private readonly TimeProvider _time;

    public PoolViewService(IDiscoveryClient discovery, IProfilesClient profiles, ICatalogClient catalog, IV1Mapper mapper, TimeProvider time)
    {
        _discovery = discovery;
        _profiles = profiles;
        _catalog = catalog;
        _mapper = mapper;
        _time = time;
    }

    public async Task<PoolPageResult> GetPoolAsync(string userId, int? limit, CancellationToken ct)
    {
        var picks = await _discovery.GetPoolAsync(userId, limit, ct);
        var cards = await CardsAsync(picks.Items.Select(PickUserIdOf).ToList(), ct);
        var drinks = await DrinksAsync(cards.Values, ct);
        var today = Today();

        List<PoolCardResult> items = [];
        foreach (var pick in picks.Items)
        {
            // A profile deleted after Discovery picked it: the card is skipped, the next page goes on.
            if (cards.TryGetValue(pick.UserId, out var card))
            {
                items.Add(new PoolCardResult(Profile(card, today), _mapper.ToTop(card.Top, drinks), pick.Affinity, pick.Kind));
            }
        }

        return new PoolPageResult(items);
    }

    public async Task<ReceivedLikePageResult> ListReceivedLikesAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var likes = await _discovery.ListReceivedLikesAsync(userId, page, pageSize, ct);
        var cards = await CardsAsync(likes.Items.Select(LikeUserIdOf).ToList(), ct);
        var drinks = await DrinksAsync(cards.Values, ct);
        var today = Today();

        List<ReceivedLikeResult> items = [];
        foreach (var like in likes.Items)
        {
            if (cards.TryGetValue(like.UserId, out var card))
            {
                items.Add(new ReceivedLikeResult(Profile(card, today), _mapper.ToTop(card.Top, drinks), like.LikedAt));
            }
        }

        return new ReceivedLikePageResult(items, likes.Page, likes.PageSize, likes.Total);
    }

    private async Task<Dictionary<string, ProfileCardDto>> CardsAsync(List<string> userIds, CancellationToken ct)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var cards = await _profiles.GetCardsAsync(new ProfileCardsDto(userIds, TopPerCategory), ct);
        return cards.ToDictionary(CardUserIdOf, StringComparer.Ordinal);
    }

    private async Task<Dictionary<Guid, CatalogDrink>> DrinksAsync(IEnumerable<ProfileCardDto> cards, CancellationToken ct)
    {
        var ids = cards.SelectMany(TopOf).Select(DrinkIdOf).Distinct().ToList();
        var drinks = new Dictionary<Guid, CatalogDrink>();
        foreach (var chunk in ids.Chunk(CatalogBatchSize))
        {
            foreach (var drink in await _catalog.GetManyAsync(chunk, ct))
            {
                drinks[drink.Id] = drink;
            }
        }

        return drinks;
    }

    private ProfileResult Profile(ProfileCardDto card, DateOnly today)
    {
        return _mapper.ToProfile(card.Profile, card.Counts, isMe: false, today);
    }

    private DateOnly Today()
    {
        return DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
    }

    private static string PickUserIdOf(PoolPickDto pick)
    {
        return pick.UserId;
    }

    private static string LikeUserIdOf(ReceivedLikeDto like)
    {
        return like.UserId;
    }

    private static string CardUserIdOf(ProfileCardDto card)
    {
        return card.Profile.UserId;
    }

    private static IReadOnlyList<RankedDrinkDto> TopOf(ProfileCardDto card)
    {
        return card.Top;
    }

    private static Guid DrinkIdOf(RankedDrinkDto drink)
    {
        return drink.DrinkId;
    }
}
