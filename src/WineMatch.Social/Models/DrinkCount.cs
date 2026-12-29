namespace WineMatch.Social.Models;

/// <summary>How many tasting posts have the drink.</summary>
public sealed record DrinkCount(Guid DrinkId, int Count);
