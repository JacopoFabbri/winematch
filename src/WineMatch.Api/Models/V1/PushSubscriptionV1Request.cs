namespace WineMatch.Api.Models.V1;

public sealed record PushSubscriptionV1Request(string? Endpoint, byte[]? P256dh, byte[]? Auth);
