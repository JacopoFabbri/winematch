namespace WineMatch.Api.Models.Profiles;

/// <summary><see cref="Outgoing"/> and <see cref="Incoming"/>: "None", "Pending" or "Accepted".</summary>
public sealed record RelationDto(string Outgoing, string Incoming, bool CanSeePrivate);
