namespace WineMatch.Api.Models.V1;

/// <summary>The 18+ self-declaration: the birth date (18 or more years ago) and the ticked box.</summary>
public sealed record DeclareAgeV1Request(DateOnly? BirthDate, bool Adult);
