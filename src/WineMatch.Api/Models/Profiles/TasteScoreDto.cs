namespace WineMatch.Api.Models.Profiles;

/// <summary>Body of the update of an entry and of the save of a vintage.</summary>
public sealed record TasteScoreDto(int Score, string? Note);
