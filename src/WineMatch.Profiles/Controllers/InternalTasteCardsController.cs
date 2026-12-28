using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Controllers;

/// <summary>Called by the gateway only: reads for any user with access, writes only on the caller's own card.</summary>
[ApiController]
[Route("internal/profiles/{userId}/card")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalTasteCardsController : ControllerBase
{
    private readonly ITasteCardService _card;

    public InternalTasteCardsController(ITasteCardService card)
    {
        _card = card;
    }

    [HttpGet]
    public Task<TasteCardPage> List(string userId, [FromQuery] DrinkCategory category, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _card.ListAsync(userId, category, page, pageSize, ct);
    }

    [HttpGet("summary")]
    public Task<TasteCardSummary> Summary(string userId, CancellationToken ct)
    {
        return _card.SummaryAsync(userId, ct);
    }

    [HttpGet("{drinkId:guid}")]
    public Task<TasteEntryView> Get(string userId, Guid drinkId, CancellationToken ct)
    {
        return _card.GetAsync(userId, drinkId, ct);
    }

    [HttpPost]
    public Task<TasteEntryView> Add(string userId, AddTasteEntryRequest request, CancellationToken ct)
    {
        return _card.AddAsync(userId, request, ct);
    }

    [HttpPut("{drinkId:guid}")]
    public Task<TasteEntryView> Update(string userId, Guid drinkId, UpdateTasteEntryRequest request, CancellationToken ct)
    {
        return _card.UpdateAsync(userId, drinkId, request, ct);
    }

    [HttpPost("{drinkId:guid}/move")]
    public Task<TasteEntryView> Move(string userId, Guid drinkId, MoveTasteEntryRequest request, CancellationToken ct)
    {
        return _card.MoveAsync(userId, drinkId, request, ct);
    }

    [HttpDelete("{drinkId:guid}")]
    public async Task<IActionResult> Remove(string userId, Guid drinkId, CancellationToken ct)
    {
        await _card.RemoveAsync(userId, drinkId, ct);
        return NoContent();
    }

    [HttpPut("{drinkId:guid}/vintages/{year:int}")]
    public Task<TasteEntryView> SaveVintage(string userId, Guid drinkId, int year, SaveVintageRequest request, CancellationToken ct)
    {
        return _card.SaveVintageAsync(userId, drinkId, year, request, ct);
    }

    [HttpDelete("{drinkId:guid}/vintages/{year:int}")]
    public async Task<IActionResult> RemoveVintage(string userId, Guid drinkId, int year, CancellationToken ct)
    {
        await _card.RemoveVintageAsync(userId, drinkId, year, ct);
        return NoContent();
    }
}
