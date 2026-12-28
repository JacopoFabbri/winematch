namespace WineMatch.Profiles.Models;

/// <summary>The fields of a profile, trimmed and checked.</summary>
public sealed record ProfileDraft(string DisplayName, DateOnly BirthDate, Gender? Gender, City City, string? Bio);
