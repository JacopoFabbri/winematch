namespace WineMatch.Profiles.Models;

/// <summary>How many taste cards have the drink.</summary>
public sealed record DrinkCount(Guid DrinkId, int Count);
