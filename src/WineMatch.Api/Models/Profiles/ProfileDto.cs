namespace WineMatch.Api.Models.Profiles;

/// <summary>A profile as the Profiles service answers it; <see cref="Gender"/> is the name of its enum.</summary>
public sealed record ProfileDto(string UserId, string DisplayName, DateOnly BirthDate, string? Gender, ProfileCity City, string? Bio, DateTimeOffset UpdatedAt);
