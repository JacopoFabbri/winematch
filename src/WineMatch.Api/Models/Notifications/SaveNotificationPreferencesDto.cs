namespace WineMatch.Api.Models.Notifications;

public sealed record SaveNotificationPreferencesDto(string? Language, string? Email, IReadOnlyList<ChannelPreferenceDto>? Items);
