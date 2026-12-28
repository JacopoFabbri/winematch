using WineMatch.ServiceDefaults.Models;
using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.Services.INT;

/// <summary>Catalog use cases, called by the gateway after it has checked the caller.</summary>
public interface IDrinkService
{
    Task<DrinkPage> SearchAsync(string? text, DrinkCategory? category, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c>.</summary>
    Task<DrinkView> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<DrinkView>> GetManyAsync(DrinkBatchRequest request, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c> of the fields.</summary>
    Task<DrinkView> ProposeAsync(ProposeDrinkRequest request, CancellationToken ct);

    Task<DrinkPage> ListProposedByAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<DrinkPage> ListPendingAsync(int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c> or <c>DRINK_NOT_PENDING</c>.</summary>
    Task<DrinkView> ReviewAsync(Guid id, ReviewDrinkRequest request, CancellationToken ct);

    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
