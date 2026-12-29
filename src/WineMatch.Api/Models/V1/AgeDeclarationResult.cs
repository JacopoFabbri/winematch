namespace WineMatch.Api.Models.V1;

/// <summary>The declaration the user made: the profile form starts from its birth date.</summary>
public sealed record AgeDeclarationResult(DateOnly BirthDate, DateTimeOffset DeclaredAt);
