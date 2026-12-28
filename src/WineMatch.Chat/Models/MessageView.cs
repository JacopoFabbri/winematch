namespace WineMatch.Chat.Models;

public sealed record MessageView(long Seq, string Kind, string SenderUserId, Guid SenderDeviceId, long Epoch, byte[] Data, DateTimeOffset SentAt);
