using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Discovery.Models;

/// <summary>A drink of a taste card: 1 is the favourite of its category, the score is 1-100.</summary>
public sealed record SnapshotEntry(string UserId, Guid DrinkId, DrinkCategory Category, int Position, int Score);
