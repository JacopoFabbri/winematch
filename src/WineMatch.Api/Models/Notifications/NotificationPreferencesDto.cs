namespace WineMatch.Api.Models.Notifications;

public sealed record NotificationPreferencesDto(string Language, bool HasEmail, int PushSubscriptions, IReadOnlyList<ChannelPreferenceDto> Items);
