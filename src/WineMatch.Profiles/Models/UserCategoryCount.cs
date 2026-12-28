using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Models;

/// <summary>Row of the count per user and category.</summary>
public sealed record UserCategoryCount(string UserId, DrinkCategory Category, int Count);
