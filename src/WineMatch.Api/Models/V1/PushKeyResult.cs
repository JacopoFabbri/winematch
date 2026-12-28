namespace WineMatch.Api.Models.V1;

/// <summary>The VAPID public key (base64url) for <c>PushManager.subscribe</c>.</summary>
public sealed record PushKeyResult(string PublicKey);
