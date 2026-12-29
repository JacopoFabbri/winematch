namespace WineMatch.Profiles.Models;

/// <summary>The birth date and the ticked "I declare I am an adult" box.</summary>
public sealed record DeclareAgeRequest(DateOnly? BirthDate, bool Adult);
