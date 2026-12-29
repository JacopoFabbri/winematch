using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Blocks;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Discovery;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.Services.IMPL;

public sealed class PoolViewService : IPoolViewService
{
    /// <summary>Drinks shown per category on a card; the whole ranking is on the profile page.</summary>
    internal const int TopPerCategory = 3;

    /// <summary>The batch limit of the Catalog.</summary>
    private const int CatalogBatchSize = 100;

    /// <summary>About one card in ten is an event: the events are picked among this many upcoming ones.</summary>
    private const int EventCandidates = 20;
    private const int CardsPerEvent = 10;
    private const string EventKind = "Event";

    private readonly IDiscoveryClient _discovery;
    private readonly IProfilesClient _profiles;
    private readonly ICatalogClient _catalog;
    private readonly IEventsClient _events;
    private readonly IDisplayNameSubService _names;
    private readonly IBlockCheckSubService _blocks;
    private readonly IV1Mapper _mapper;
    private readonly IEventsV1Mapper _eventMapper;
    private readonly TimeProvider _time;

    public PoolViewService(
        IDiscoveryClient discovery,
        IProfilesClient profiles,
        ICatalogClient catalog,
        IEventsClient events,
        IDisplayNameSubService names,
        IBlockCheckSubService blocks,
        IV1Mapper mapper,
        IEventsV1Mapper eventMapper,
        TimeProvider time)
    {
        _discovery = discovery;
        _profiles = profiles;
        _catalog = catalog;
        _events = events;
        _names = names;
        _blocks = blocks;
        _mapper = mapper;
        _eventMapper = eventMapper;
        _time = time;
    }

    public async Task<PoolPageResult> GetPoolAsync(string userId, int? limit, CancellationToken ct)
    {
        var picks = await _discovery.GetPoolAsync(userId, limit, ct);
        var blocked = await _blocks.GetAsync(userId, ct);
        var cards = await CardsAsync(picks.Items.Select(PickUserIdOf).ToList(), ct);
        var drinks = await DrinksAsync(cards.Values, ct);
        var today = Today();

        List<PoolCardResult> items = [];
        foreach (var pick in picks.Items)
        {
            // A profile deleted after Discovery picked it, or blocked: the card is skipped, the next page goes on.
            if (cards.TryGetValue(pick.UserId, out var card) && !blocked.Contains(pick.UserId))
            {
                items.Add(new PoolCardResult(Profile(card, today), _mapper.ToTop(card.Top, drinks), pick.Affinity, pick.Kind));
            }
        }

        await AddEventsAsync(userId, items, blocked, ct);
        return new PoolPageResult(items);
    }

    public async Task LikeAsync(string userId, string likedId, CancellationToken ct)
    {
        await _blocks.EnsureNotBlockedAsync(userId, likedId, ct);
        await _discovery.LikeAsync(userId, likedId, ct);
    }

    public async Task MarkSeenAsync(string userId, MarkSeenV1Request request, CancellationToken ct)
    {
        if (request.UserIds is { Count: > 0 } userIds)
        {
            await _discovery.MarkSeenAsync(userId, new MarkSeenDto(userIds), ct);
        }

        if (request.EventIds is { Count: > 0 } eventIds)
        {
            await _events.MarkPoolSeenAsync(userId, new MarkPoolEventsSeenDto(eventIds), ct);
        }
    }

    public async Task<ReceivedLikePageResult> ListReceivedLikesAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var likes = await _discovery.ListReceivedLikesAsync(userId, page, pageSize, ct);
        var blocked = await _blocks.GetAsync(userId, ct);
        var cards = await CardsAsync(likes.Items.Select(LikeUserIdOf).ToList(), ct);
        var drinks = await DrinksAsync(cards.Values, ct);
        var today = Today();

        List<ReceivedLikeResult> items = [];
        foreach (var like in likes.Items)
        {
            if (cards.TryGetValue(like.UserId, out var card) && !blocked.Contains(like.UserId))
            {
                items.Add(new ReceivedLikeResult(Profile(card, today), _mapper.ToTop(card.Top, drinks), like.LikedAt));
            }
        }

        return new ReceivedLikePageResult(items, likes.Page, likes.PageSize, likes.Total);
    }

    /// <summary>
    /// Upcoming public events of the pool's city or country, the ones whose organizer's taste is closest first, one
    /// every <see cref="CardsPerEvent"/> cards (at least one when there are events), spread through the page.
    /// </summary>
    private async Task AddEventsAsync(string userId, List<PoolCardResult> items, BlockSet blocked, CancellationToken ct)
    {
        var settings = await _discovery.GetSettingsAsync(userId, ct);
        var candidates = new List<EventDto>();
        foreach (var candidate in await _events.ListForPoolAsync(userId, settings.CountryCode, settings.CityOsmId, EventCandidates, ct))
        {
            if (!blocked.Contains(candidate.OrganizerId))
            {
                candidates.Add(candidate);
            }
        }

        if (candidates.Count == 0)
        {
            return;
        }

        var organizers = candidates.Select(OrganizerOf).Distinct(StringComparer.Ordinal).ToList();
        var affinities = (await _discovery.GetAffinitiesAsync(userId, new AffinityRequestDto(organizers), ct)).ToDictionary(AffinityUserIdOf, AffinityOf, StringComparer.Ordinal);
        var wanted = Math.Max(1, (items.Count + (CardsPerEvent / 2)) / CardsPerEvent);
        var picked = candidates.OrderByDescending(e => OrganizerAffinity(affinities, e)).Take(wanted).ToList();
        var names = await _names.GetAsync(picked.Select(OrganizerOf).ToList(), ct);
        var step = Math.Max(1, items.Count / picked.Count);
        for (var i = picked.Count - 1; i >= 0; i--)
        {
            var item = picked[i];
            var card = new PoolCardResult(null, [], OrganizerAffinity(affinities, item), EventKind, _eventMapper.ToEvent(item, names, userId));
            items.Insert(Math.Min(items.Count, (i * step) + (step / 2)), card);
        }
    }

    private static string OrganizerOf(EventDto item)
    {
        return item.OrganizerId;
    }

    private static string AffinityUserIdOf(UserAffinityDto affinity)
    {
        return affinity.UserId;
    }

    private static int AffinityOf(UserAffinityDto affinity)
    {
        return affinity.Affinity;
    }

    private static int OrganizerAffinity(Dictionary<string, int> affinities, EventDto item)
    {
        return affinities.GetValueOrDefault(item.OrganizerId);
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
