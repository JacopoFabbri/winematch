namespace WineMatch.Catalog.Models;

/// <summary>A drink of the catalog and how much of its name and producer the label contains, 0-100.</summary>
public sealed record LabelMatch(DrinkView Drink, int Score);
