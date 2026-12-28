namespace WineMatch.Api.Models.Profiles;

public sealed record TasteCardPageDto(IReadOnlyList<TasteEntryDto> Items, int Page, int PageSize, int Total);
