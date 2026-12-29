using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

/// <summary>
/// Publishes the chat events. A broker failure is logged and never fails the request: the realtime events only
/// speed up what the devices also find when they sync, and a lost notification is not worth a lost message.
/// </summary>
public interface IChatEventsSubService
{
    Task MessageSentAsync(RequiredConversation chat, long seq, MessageKind kind, string senderId, DateTimeOffset now, CancellationToken ct);

    Task TransitionAsync(RequiredConversation chat, string senderId, ApplicationTransition transition, DateTimeOffset now, CancellationToken ct);

    /// <summary>Only to <paramref name="audience"/>: the read receipts may be off.</summary>
    Task ReadAsync(RequiredConversation chat, string readerId, IReadOnlyList<string> audience, DateTimeOffset now, CancellationToken ct);

    /// <summary>Only to <paramref name="audience"/>: "is typing" may be off.</summary>
    Task TypingAsync(RequiredConversation chat, string userId, IReadOnlyList<string> audience, DateTimeOffset now, CancellationToken ct);

    Task MembersChangedAsync(MembersChange change, DateTimeOffset now, CancellationToken ct);

    Task RemovedAsync(RemovedConversation removed, DateTimeOffset now, CancellationToken ct);
}
