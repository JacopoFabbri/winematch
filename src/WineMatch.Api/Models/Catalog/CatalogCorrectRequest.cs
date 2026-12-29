using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.Catalog;

public sealed record CatalogCorrectRequest(DrinkCategory Category, string? Name, string? Producer, string? Country);
