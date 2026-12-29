using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.V1;

/// <summary>What an admin may correct on a drink in review; an empty producer or country clears it.</summary>
public sealed record CorrectDrinkV1Request(DrinkCategory Category, string? Name, string? Producer, string? Country);
