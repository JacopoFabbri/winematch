namespace WineMatch.Profiles.Models;

public sealed record ProfileView(
    string UserId,
    string DisplayName,
    DateOnly BirthDate,
    Gender? Gender,
    City City,
    string? Bio,
    DateTimeOffset UpdatedAt);
