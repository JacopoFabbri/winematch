namespace WineMatch.Api.Models.Profiles;

public sealed record SaveProfileDto(string? DisplayName, DateOnly? BirthDate, string? Gender, ProfileCity? City, string? Bio);
