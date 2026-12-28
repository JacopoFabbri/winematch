namespace WineMatch.Profiles.Models;

public sealed record SaveProfileRequest(string? DisplayName, DateOnly? BirthDate, Gender? Gender, City? City, string? Bio);
