namespace WineMatch.Profiles.Models;

/// <summary>A list of user ids in a record: an internal endpoint never returns a bare JSON array of strings.</summary>
public sealed record UserIdList(IReadOnlyList<string> UserIds);
