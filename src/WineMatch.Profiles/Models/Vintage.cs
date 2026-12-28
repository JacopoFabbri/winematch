namespace WineMatch.Profiles.Models;

/// <summary>A vintage of a drink in the taste card, with its own score: separate from the score of the drink.</summary>
public sealed record Vintage
{
    public const int MinYear = 1800;

    public required string UserId { get; init; }

    public required Guid DrinkId { get; init; }

    public required int Year { get; init; }

    public required int Score { get; init; }

    public string? Note { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    public static Vintage Create(string userId, Guid drinkId, int year, TasteScore score, DateTimeOffset now)
    {
        return new()
        {
            UserId = userId,
            DrinkId = drinkId,
            Year = year,
            Score = score.Score,
            Note = score.Note,
            UpdatedAt = now,
        };
    }

    public VintageView ToView()
    {
        return new VintageView(Year, Score, Note);
    }
}
