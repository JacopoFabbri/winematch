using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.V1;

/// <summary>The drink as it was when the post was written.</summary>
public sealed record PostDrinkResult(Guid Id, DrinkCategory Category, string Name, string? Producer);
