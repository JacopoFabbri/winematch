namespace WineMatch.Api.Models.V1;

public sealed record DrinkPageResult(IReadOnlyList<DrinkResult> Items, int Page, int PageSize, int Total);
