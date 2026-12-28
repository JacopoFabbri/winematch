namespace WineMatch.Notifications.Models;

/// <summary>The VAPID public key, base64url, as <c>PushManager.subscribe</c> takes it.</summary>
public sealed record PushKeyView(string PublicKey);
