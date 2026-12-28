using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Services.INT;

/// <summary>The taste card of a user: one ranking per category, scores, notes and vintages.</summary>
public interface ITasteCardService
{
    Task<TasteCardPage> ListAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct);

    Task<TasteCardSummary> SummaryAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryView> GetAsync(string userId, Guid drinkId, CancellationToken ct);

    /// <summary>
    /// Throws <c>VALIDATION_FAILED</c>, <c>DRINK_NOT_FOUND</c>, <c>DRINK_NOT_APPROVED</c> or <c>TASTE_ENTRY_EXISTS</c>.
    /// </summary>
    Task<TasteEntryView> AddAsync(string userId, AddTasteEntryRequest request, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> or <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryView> UpdateAsync(string userId, Guid drinkId, UpdateTasteEntryRequest request, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryView> MoveAsync(string userId, Guid drinkId, MoveTasteEntryRequest request, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task RemoveAsync(string userId, Guid drinkId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> or <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryView> SaveVintageAsync(string userId, Guid drinkId, int year, SaveVintageRequest request, CancellationToken ct);

    /// <summary>Throws <c>VINTAGE_NOT_FOUND</c>.</summary>
    Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct);
}
