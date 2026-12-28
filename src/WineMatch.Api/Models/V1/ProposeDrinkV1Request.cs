using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.V1;

/// <summary>A drink not found in the catalog: it stays pending, and out of the cards, until an admin approves it.</summary>
public sealed record ProposeDrinkV1Request(DrinkCategory Category, string? Name, string? Producer, string? Style, string? Country, string? Region, decimal? Abv);
