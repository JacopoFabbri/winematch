namespace WineMatch.Api.Models.V1;

/// <summary><see cref="Score"/>: how much of the drink's name and producer the label contains, 0-100.</summary>
public sealed record LabelMatchItemResult(DrinkResult Drink, int Score);
