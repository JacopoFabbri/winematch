namespace WineMatch.Chat.Models;

/// <summary>An MLS message, stored as it arrived. <c>Seq</c> orders the messages of a chat for every device.</summary>
public sealed record MlsMessage
{
    public long Seq { get; init; }

    public required Guid ConversationId { get; init; }

    public required string SenderUserId { get; init; }

    public required Guid SenderDeviceId { get; init; }

    public required MessageKind Kind { get; init; }

    public required long Epoch { get; init; }

    public required byte[] Data { get; init; }

    public required DateTimeOffset SentAt { get; init; }

    public static MlsMessage Create(Guid conversationId, Device sender, MessageKind kind, long epoch, byte[] data, DateTimeOffset now)
    {
        return new() { ConversationId = conversationId, SenderUserId = sender.UserId, SenderDeviceId = sender.DeviceId, Kind = kind, Epoch = epoch, Data = data, SentAt = now };
    }

    public static MessageView ToView(MlsMessage message)
    {
        return new MessageView(message.Seq, message.Kind.ToString(), message.SenderUserId, message.SenderDeviceId, message.Epoch, message.Data, message.SentAt);
    }
}
