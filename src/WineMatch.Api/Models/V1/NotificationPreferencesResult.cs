namespace WineMatch.Api.Models.V1;

public sealed record NotificationPreferencesResult(string Language, bool HasEmail, int PushSubscriptions, IReadOnlyList<NotificationChannelsResult> Items);
