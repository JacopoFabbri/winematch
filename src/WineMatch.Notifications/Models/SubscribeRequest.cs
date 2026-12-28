namespace WineMatch.Notifications.Models;

public sealed record SubscribeRequest(string? Endpoint, byte[]? P256dh, byte[]? Auth);
