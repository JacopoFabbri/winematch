using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Services.INT;

/// <summary>Card entries from Profiles joined with their drinks from the Catalog.</summary>
public interface ITasteCardViewService
{
    Task<TasteCardPageResult> ListAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryResult> GetAsync(string userId, Guid drinkId, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c>, <c>DRINK_NOT_APPROVED</c>, <c>TASTE_ENTRY_EXISTS</c> or <c>VALIDATION_FAILED</c>.</summary>
    Task<TasteEntryResult> AddAsync(string userId, AddTasteEntryV1Request request, CancellationToken ct);

    Task<TasteEntryResult> UpdateAsync(string userId, Guid drinkId, TasteScoreV1Request request, CancellationToken ct);

    Task<TasteEntryResult> MoveAsync(string userId, Guid drinkId, MoveTasteEntryV1Request request, CancellationToken ct);

    Task<TasteEntryResult> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScoreV1Request request, CancellationToken ct);
}
