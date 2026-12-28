namespace WineMatch.Profiles.Models;

/// <summary>A page of one category of the card, in ranking order.</summary>
public sealed record TasteCardPage(IReadOnlyList<TasteEntryView> Items, int Page, int PageSize, int Total);
