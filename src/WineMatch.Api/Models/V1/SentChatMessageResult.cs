namespace WineMatch.Api.Models.V1;

public sealed record SentChatMessageResult(long Seq, DateTimeOffset SentAt, ChatResult Chat);
