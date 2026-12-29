namespace WineMatch.Api.Models.Profiles;

/// <summary>Who the user blocked and who blocked the user.</summary>
public sealed record BlockedIdsDto(IReadOnlyList<string> Blocked, IReadOnlyList<string> BlockedBy);
