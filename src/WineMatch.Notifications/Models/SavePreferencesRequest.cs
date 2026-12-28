namespace WineMatch.Notifications.Models;

/// <summary><c>Email</c> is set by the gateway from the account, never typed by the user.</summary>
public sealed record SavePreferencesRequest(string? Language, string? Email, IReadOnlyList<TypePreference>? Items);
