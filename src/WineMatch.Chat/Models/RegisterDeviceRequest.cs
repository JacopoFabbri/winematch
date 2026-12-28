namespace WineMatch.Chat.Models;

public sealed record RegisterDeviceRequest(byte[]? SignaturePublicKey);
