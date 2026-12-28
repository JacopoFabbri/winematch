namespace WineMatch.Notifications.Models;

/// <summary>The part of a profile of Profiles that Notifications reads.</summary>
public sealed record ProfileName(string UserId, string DisplayName);
