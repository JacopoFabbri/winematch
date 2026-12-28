namespace WineMatch.Api.Models.V1;

/// <summary>
/// <see cref="Outgoing"/>: the viewer's follow of the profile; <see cref="Incoming"/>: the profile's follow of the
/// viewer ("None", "Pending" or "Accepted"). <see cref="CanSeePrivate"/>: photos and posts are visible.
/// </summary>
public sealed record RelationResult(string Outgoing, string Incoming, bool CanSeePrivate);
