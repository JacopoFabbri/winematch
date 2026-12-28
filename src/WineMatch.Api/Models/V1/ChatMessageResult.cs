namespace WineMatch.Api.Models.V1;

/// <summary>An MLS message, encrypted end to end: the server never sees its content.</summary>
public sealed record ChatMessageResult(long Seq, string Kind, string SenderUserId, Guid SenderDeviceId, long Epoch, byte[] Data, DateTimeOffset SentAt);
