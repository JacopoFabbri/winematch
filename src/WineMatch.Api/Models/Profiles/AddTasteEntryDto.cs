namespace WineMatch.Api.Models.Profiles;

public sealed record AddTasteEntryDto(Guid DrinkId, int Score, string? Note, int? Position);
