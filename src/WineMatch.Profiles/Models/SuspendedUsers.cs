namespace WineMatch.Profiles.Models;

/// <summary>The suspended ones among the users asked for.</summary>
public sealed record SuspendedUsers(IReadOnlyList<string> UserIds);
