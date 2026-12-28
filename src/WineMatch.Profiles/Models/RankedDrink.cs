using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Models;

/// <summary>A drink of a taste card without note and vintages: what the pool reads and shows.</summary>
public sealed record RankedDrink(string UserId, Guid DrinkId, DrinkCategory Category, int Position, int Score);
