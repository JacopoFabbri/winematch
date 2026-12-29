namespace WineMatch.Api.Models.Profiles;

public sealed record DeclareAgeDto(DateOnly? BirthDate, bool Adult);
