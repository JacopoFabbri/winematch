namespace WineMatch.Api.Models.Profiles;

public sealed record ProfileCardsDto(IReadOnlyList<string> UserIds, int? PerCategory);
