namespace WineMatch.Api.Models.Catalog;

public sealed record CatalogDrinkPage(IReadOnlyList<CatalogDrink> Items, int Page, int PageSize, int Total);
