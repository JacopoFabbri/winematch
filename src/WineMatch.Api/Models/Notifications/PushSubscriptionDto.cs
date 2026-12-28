namespace WineMatch.Api.Models.Notifications;

public sealed record PushSubscriptionDto(string? Endpoint, byte[]? P256dh, byte[]? Auth);
