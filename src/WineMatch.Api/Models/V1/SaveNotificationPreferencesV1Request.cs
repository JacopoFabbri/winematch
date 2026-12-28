namespace WineMatch.Api.Models.V1;

/// <summary>The email address is the account's, from the session: never typed here.</summary>
public sealed record SaveNotificationPreferencesV1Request(string? Language, IReadOnlyList<NotificationChannelsV1Request>? Items);
