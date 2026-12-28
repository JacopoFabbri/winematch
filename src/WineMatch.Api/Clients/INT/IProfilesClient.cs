using WineMatch.Api.Models.Profiles;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Profiles service. Errors arrive as <c>WineMatchException</c> with the service's code.</summary>
public interface IProfilesClient
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c>.</summary>
    Task<ProfileDto> GetAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    Task<ProfileDto> SaveAsync(string userId, SaveProfileDto request, CancellationToken ct);

    Task<TasteCardPageDto> ListCardAsync(string userId, DrinkCategory category, int? page, int? pageSize, CancellationToken ct);

    Task<TasteCardSummaryDto> SummaryAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>TASTE_ENTRY_NOT_FOUND</c>.</summary>
    Task<TasteEntryDto> GetEntryAsync(string userId, Guid drinkId, CancellationToken ct);

    Task<TasteEntryDto> AddEntryAsync(string userId, AddTasteEntryDto request, CancellationToken ct);

    Task<TasteEntryDto> UpdateEntryAsync(string userId, Guid drinkId, TasteScoreDto request, CancellationToken ct);

    Task<TasteEntryDto> MoveEntryAsync(string userId, Guid drinkId, MoveTasteEntryDto request, CancellationToken ct);

    Task RemoveEntryAsync(string userId, Guid drinkId, CancellationToken ct);

    Task<TasteEntryDto> SaveVintageAsync(string userId, Guid drinkId, int year, TasteScoreDto request, CancellationToken ct);

    Task RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct);

    Task<TestAccountsResultDto> SeedTestAccountsAsync(TestAccountsDto request, CancellationToken ct);

    /// <summary>The cards in the order of the ids, users without a profile left out.</summary>
    Task<IReadOnlyList<ProfileCardDto>> GetCardsAsync(ProfileCardsDto request, CancellationToken ct);
}
