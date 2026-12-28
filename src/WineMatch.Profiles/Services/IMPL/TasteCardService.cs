using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Services.IMPL;

public sealed class TasteCardService : ITasteCardService
{
    private readonly ITasteScoreSubService _scores;
    private readonly IDrinkCheckSubService _drinks;
    private readonly ITasteCardStoreSubService _card;
    private readonly IProfileChangeSubService _changes;
    private readonly TimeProvider _time;

    public TasteCardService(
        ITasteScoreSubService scores,
        IDrinkCheckSubService drinks,
        ITasteCardStoreSubService card,
        IProfileChangeSubService changes,
        TimeProvider time)
    {
        _scores = scores;
        _drinks = drinks;
        _card = card;
        _changes = changes;
        _time = time;
    }

    public Task<TasteCardPage> ListAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct)
    {
        return _card.ListAsync(userId, category, PageRequest.Create(page, pageSize), ct);
    }

    public Task<TasteCardSummary> SummaryAsync(string userId, CancellationToken ct)
    {
        return _card.SummaryAsync(userId, ct);
    }

    public Task<TasteEntryView> GetAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        return _card.GetAsync(userId, drinkId, ct);
    }

    public async Task<TasteEntryView> AddAsync(string userId, AddTasteEntryRequest request, CancellationToken ct)
    {
        var score = _scores.Validate(request.Score, request.Note);
        var drink = await _drinks.RequireApprovedAsync(request.DrinkId, ct);
        var now = _time.GetUtcNow();
        var entry = await _card.AddAsync(userId, drink, score, request.Position, now, ct);
        await _changes.TouchAsync(userId, now, ct);
        return entry;
    }

    public async Task<TasteEntryView> UpdateAsync(string userId, Guid drinkId, UpdateTasteEntryRequest request, CancellationToken ct)
    {
        var score = _scores.Validate(request.Score, request.Note);
        var now = _time.GetUtcNow();
        var entry = await _card.UpdateAsync(userId, drinkId, score, now, ct);
        await _changes.TouchAsync(userId, now, ct);
        return entry;
    }

    public async Task<TasteEntryView> MoveAsync(string userId, Guid drinkId, MoveTasteEntryRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var entry = await _card.MoveAsync(userId, drinkId, request.Position, now, ct);
        await _changes.TouchAsync(userId, now, ct);
        return entry;
    }

    public async Task RemoveAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        await _card.RemoveAsync(userId, drinkId, ct);
        await _changes.TouchAsync(userId, _time.GetUtcNow(), ct);
    }

    public Task<TasteEntryView> SaveVintageAsync(string userId, Guid drinkId, int year, SaveVintageRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        _scores.ValidateYear(year, DateOnly.FromDateTime(now.UtcDateTime));
        var score = _scores.Validate(request.Score, request.Note);
        return _card.SaveVintageAsync(userId, drinkId, year, score, now, ct);
    }

    public Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct)
    {
        return _card.RemoveVintageAsync(userId, drinkId, year, ct);
    }
}
