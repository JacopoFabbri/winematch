using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.Seed;

/// <summary>A sample post: the drink is the first of <see cref="Category"/> in the author's card.</summary>
public sealed record SeedPost(Guid Id, DrinkCategory Category, int Score, string Text, bool TagsTheOther, int Hue);
