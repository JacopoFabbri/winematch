namespace WineMatch.Api.Models.V1;

/// <summary>A drink at the top of a ranking, shown on a card: position 1 is the favourite of its category.</summary>
public sealed record TopDrinkResult(DrinkResult Drink, int Position, int Score);
