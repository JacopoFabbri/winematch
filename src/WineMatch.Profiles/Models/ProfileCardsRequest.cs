namespace WineMatch.Profiles.Models;

/// <summary>The cards to show (pool, likes received), each with the first <paramref name="PerCategory"/> drinks per category.</summary>
public sealed record ProfileCardsRequest(IReadOnlyList<string> UserIds, int? PerCategory)
{
    public const int MaxUsers = 50;
    public const int MaxPerCategory = 10;
    public const int DefaultPerCategory = 5;
}
