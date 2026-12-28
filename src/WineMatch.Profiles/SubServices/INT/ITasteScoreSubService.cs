using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Checks of the values a user writes in the card.</summary>
public interface ITasteScoreSubService
{
    /// <summary>Score 1-100, note up to 500 characters. Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    TasteScore Validate(int score, string? note);

    /// <summary>From 1800 to the current year. Throws <c>VALIDATION_FAILED</c>.</summary>
    void ValidateYear(int year, DateOnly today);
}
