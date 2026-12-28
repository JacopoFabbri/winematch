namespace WineMatch.Profiles.Models;

/// <summary>A profile with the top of each ranking and how many drinks each category holds.</summary>
public sealed record ProfileCard(ProfileView Profile, TasteCardSummary Counts, IReadOnlyList<RankedDrink> Top);
