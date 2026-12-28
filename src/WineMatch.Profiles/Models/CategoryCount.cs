using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Models;

/// <summary>Row of the count per category.</summary>
internal sealed record CategoryCount(DrinkCategory Category, int Count);
