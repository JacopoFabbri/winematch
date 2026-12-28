namespace WineMatch.Api.Models.Chat;

public sealed record ChatMessageDto(long Seq, string Kind, string SenderUserId, Guid SenderDeviceId, long Epoch, byte[] Data, DateTimeOffset SentAt);
