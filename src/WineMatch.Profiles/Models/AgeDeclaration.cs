namespace WineMatch.Profiles.Models;

/// <summary>
/// The user's statement of being an adult (decided with the product owner, 29/12/2026: self-declaration, no external
/// provider): the birth date given (18+ on that day) and when. It is what opens the application, so it is kept as the
/// record of the statement; it goes with the account (deletion and export).
/// </summary>
public sealed record AgeDeclaration
{
    public required string UserId { get; init; }

    public required DateOnly BirthDate { get; init; }

    public required DateTimeOffset DeclaredAt { get; init; }

    public static AgeDeclaration Create(string userId, DateOnly birthDate, DateTimeOffset now)
    {
        return new() { UserId = userId, BirthDate = birthDate, DeclaredAt = now };
    }
}
