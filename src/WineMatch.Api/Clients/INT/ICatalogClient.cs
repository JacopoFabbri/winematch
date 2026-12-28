using WineMatch.Api.Models.Catalog;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Catalog service. Errors arrive as <c>WineMatchException</c> with the Catalog's code.</summary>
public interface ICatalogClient
{
    Task<CatalogDrinkPage> SearchAsync(string? text, DrinkCategory? category, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c>.</summary>
    Task<CatalogDrink> GetAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<CatalogDrink>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    Task<CatalogDrink> ProposeAsync(CatalogProposeRequest request, CancellationToken ct);

    Task<CatalogDrinkPage> ListProposedByAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<CatalogDrinkPage> ListPendingAsync(int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c> or <c>DRINK_NOT_PENDING</c>.</summary>
    Task<CatalogDrink> ReviewAsync(Guid id, CatalogReviewRequest request, CancellationToken ct);
}
