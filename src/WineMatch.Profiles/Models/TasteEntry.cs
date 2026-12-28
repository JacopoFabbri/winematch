using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Models;

/// <summary>
/// A drink in a user's taste card. <see cref="Position"/> is the place in the user's ranking of that category
/// (1 = favourite), chosen by the user; <see cref="Score"/> (1-100) is independent of it.
/// </summary>
public sealed record TasteEntry
{
    public const int MinScore = 1;
    public const int MaxScore = 100;
    public const int NoteMaxLength = 500;

    public required string UserId { get; init; }

    public required Guid DrinkId { get; init; }

    public required DrinkCategory Category { get; init; }

    public required int Position { get; init; }

    public required int Score { get; init; }

    public string? Note { get; init; }

    public required DateTimeOffset AddedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    public static TasteEntry Create(string userId, Guid drinkId, DrinkCategory category, TasteScore score, DateTimeOffset now)
    {
        return new()
        {
            UserId = userId,
            DrinkId = drinkId,
            Category = category,
            Position = 0,
            Score = score.Score,
            Note = score.Note,
            AddedAt = now,
            UpdatedAt = now,
        };
    }

    public TasteEntryView ToView(IReadOnlyList<VintageView> vintages)
    {
        return new TasteEntryView(DrinkId, Category, Position, Score, Note, vintages);
    }
}
