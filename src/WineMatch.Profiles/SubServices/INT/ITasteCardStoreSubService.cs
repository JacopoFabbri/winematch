using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface ITasteCardStoreSubService
{
    Task<TasteCardPage> ListAsync(string userId, DrinkCategory category, PageRequest page, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c> (404).</summary>
    Task<TasteEntryView> GetAsync(string userId, Guid drinkId, CancellationToken ct);

    Task<TasteCardSummary> SummaryAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_EXISTS</c> (409).</summary>
    Task<TasteEntryView> AddAsync(string userId, DrinkInfo drink, TasteScore score, int? position, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryView> UpdateAsync(string userId, Guid drinkId, TasteScore score, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryView> MoveAsync(string userId, Guid drinkId, int position, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task RemoveAsync(string userId, Guid drinkId, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryView> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScore score, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws <c>VINTAGE_NOT_FOUND</c> (404).</summary>
    Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct);
}
