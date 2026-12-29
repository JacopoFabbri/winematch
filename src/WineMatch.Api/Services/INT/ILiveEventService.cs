using System.Net.ServerSentEvents;
using WineMatch.Api.Models.Live;
using WineMatch.Api.SubServices;
using WineMatch.ServiceDefaults.Contracts;

namespace WineMatch.Api.Services.INT;

/// <summary>The live stream of the open pages, fed by the events of the other services.</summary>
public interface ILiveEventService
{
    /// <summary>Throws <c>RATE_LIMITED</c> (429) when the user has too many pages open.</summary>
    LiveSubscription Open(string userId);

    IAsyncEnumerable<SseItem<LiveEvent>> StreamAsync(LiveSubscription subscription, CancellationToken ct);

    void MessageSent(ChatMessageSent message);

    void Read(ChatRead message);

    void Typing(ChatTyping message);

    void ChatStarted(ChatStarted message);

    void ChatBecamePermanent(ChatBecamePermanent message);

    /// <summary>The chat of an event changed its people: who is in and who left reload it. Also deletes the files of a deleted account.</summary>
    Task ChatMembersChangedAsync(ChatMembersChanged message, CancellationToken ct);

    /// <summary>Also deletes the chat's encrypted files from the storage.</summary>
    Task ChatRemovedAsync(ChatRemoved message, CancellationToken ct);

    void NotificationCreated(NotificationCreated message);
}
