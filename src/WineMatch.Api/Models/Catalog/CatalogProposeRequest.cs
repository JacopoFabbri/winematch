using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.Catalog;

public sealed record CatalogProposeRequest(Guid Id, string UserId, DrinkCategory Category, string? Name, string? Producer, string? Style, string? Country, string? Region, decimal? Abv);
