namespace WineMatch.Api.Models.V1;

public sealed record TasteCardPageResult(IReadOnlyList<TasteEntryResult> Items, int Page, int PageSize, int Total);
