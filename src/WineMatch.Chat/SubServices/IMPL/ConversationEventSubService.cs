using Microsoft.AspNetCore.Http;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed class ConversationEventSubService : IConversationEventSubService
{
    private readonly IConversationEventRepository _events;
    private readonly IConversationRepository _conversations;

    public ConversationEventSubService(IConversationEventRepository events, IConversationRepository conversations)
    {
        _events = events;
        _conversations = conversations;
    }

    public Task<bool> AnyAsync(Guid conversationId, CancellationToken ct)
    {
        return _events.AnyAsync(conversationId, ct);
    }

    public async Task<bool> AttachAsync(RequiredConversation chat, string senderId, Guid eventId, DateTimeOffset now, CancellationToken ct)
    {
        if (eventId == Guid.Empty)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The invitation has no event.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("eventId", FieldErrorCodes.Required) } });
        }

        if (!await _events.TryAddAsync(ConversationEvent.Create(chat.Conversation.Id, eventId, senderId, now), ct))
        {
            return false;
        }

        await _conversations.SetLastMessageAsync(chat.Conversation.Id, now, ct);
        return true;
    }

    public async Task<IReadOnlyList<ConversationEventView>> ListAsync(Guid conversationId, CancellationToken ct)
    {
        var items = await _events.ListAsync(conversationId, ct);
        return items.Select(ConversationEvent.ToView).ToList();
    }
}
