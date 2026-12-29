namespace WineMatch.Notifications.Models;

/// <summary>A browser registered for push, in an export: the keys stay out.</summary>
public sealed record ExportedPushSubscription(Guid Id, string Endpoint, DateTimeOffset CreatedAt);
