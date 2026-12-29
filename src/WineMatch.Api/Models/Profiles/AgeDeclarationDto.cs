namespace WineMatch.Api.Models.Profiles;

public sealed record AgeDeclarationDto(string UserId, DateOnly BirthDate, DateTimeOffset DeclaredAt);
