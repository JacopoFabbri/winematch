namespace WineMatch.Profiles.Models;

public sealed record SuspensionLookupRequest(IReadOnlyList<string>? UserIds);
