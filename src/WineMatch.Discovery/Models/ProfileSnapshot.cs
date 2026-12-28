namespace WineMatch.Discovery.Models;

/// <summary>What Profiles answers for one user (<c>internal/profiles/{id}/discovery</c>). Gender stays a string: Profiles owns the values.</summary>
public sealed record ProfileSnapshot(
    string UserId,
    string CountryCode,
    string CityOsmId,
    string CityName,
    DateOnly BirthDate,
    string? Gender,
    DateTimeOffset ChangedAt,
    IReadOnlyList<SnapshotEntry> Entries);
