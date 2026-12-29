using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Blocks;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed class ChatViewService : IChatViewService
{
    private readonly IChatClient _chat;
    private readonly IDisplayNameSubService _names;
    private readonly IBlockCheckSubService _blocks;
    private readonly IChatV1Mapper _mapper;

    public ChatViewService(IChatClient chat, IDisplayNameSubService names, IBlockCheckSubService blocks, IChatV1Mapper mapper)
    {
        _blocks = blocks;
        _chat = chat;
        _names = names;
        _mapper = mapper;
    }

    public async Task<ChatPageResult> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var chats = await _chat.ListAsync(userId, page, pageSize, ct);
        var names = await _names.GetAsync(chats.Items.SelectMany(ParticipantsOf).Select(UserIdOf).ToList(), ct);
        var blocked = await _blocks.GetAsync(userId, ct);
        List<ChatResult> items = [];
        foreach (var conversation in chats.Items)
        {
            // A chat with a blocked user is hidden (not deleted): it comes back if the block is removed.
            if (!HasBlocked(conversation, userId, blocked))
            {
                items.Add(_mapper.ToChat(conversation, names, blocked));
            }
        }

        return new ChatPageResult(items, chats.Page, chats.PageSize, chats.Total);
    }

    public async Task<ChatDetailResult> StartAsync(string userId, StartChatV1Request request, CancellationToken ct)
    {
        if (request.UserId is { } otherId)
        {
            await _blocks.EnsureNotBlockedAsync(userId, otherId, ct);
        }

        return await DetailAsync(await _chat.StartAsync(userId, new StartConversationDto(request.UserId), ct), BlockSet.Empty, ct);
    }

    public async Task<ChatDetailResult> GetAsync(string userId, Guid chatId, CancellationToken ct)
    {
        var detail = await _chat.GetAsync(userId, chatId, ct);
        return await DetailAsync(detail, await RequireNotBlockedAsync(detail.Conversation, userId, ct), ct);
    }

    public async Task<SentChatMessageResult> SendAsync(string userId, Guid chatId, SendChatMessageV1Request request, CancellationToken ct)
    {
        var blocked = await RequireNotBlockedAsync((await _chat.GetAsync(userId, chatId, ct)).Conversation, userId, ct);
        var sent = await _chat.SendAsync(userId, chatId, _mapper.ToSend(request), ct);
        var names = await _names.GetAsync(sent.Conversation.Participants.Select(UserIdOf).ToList(), ct);
        return new SentChatMessageResult(sent.Seq, sent.SentAt, _mapper.ToChat(sent.Conversation, names, blocked));
    }

    private async Task<ChatDetailResult> DetailAsync(ConversationDetailDto detail, BlockSet blocked, CancellationToken ct)
    {
        var names = await _names.GetAsync(detail.Conversation.Participants.Select(UserIdOf).ToList(), ct);
        var events = (detail.Events ?? []).Select(_mapper.ToEvent).ToList();
        return new ChatDetailResult(_mapper.ToChat(detail.Conversation, names, blocked), detail.Devices.Select(_mapper.ToDevice).ToList(), events);
    }

    /// <summary>A chat with a blocked user answers as missing, like a chat of someone else.</summary>
    private async Task<BlockSet> RequireNotBlockedAsync(ConversationDto conversation, string userId, CancellationToken ct)
    {
        var blocked = await _blocks.GetAsync(userId, ct);
        if (HasBlocked(conversation, userId, blocked))
        {
            throw new WineMatchException(ErrorCodes.ConversationNotFound, $"Conversation {conversation.Id} is with a blocked user.", StatusCodes.Status404NotFound);
        }

        return blocked;
    }

    /// <summary>
    /// Never the group chat of an event: the others must not disappear because of one person, whose messages the page
    /// hides (<c>ChatParticipantResult.Hidden</c>).
    /// </summary>
    private static bool HasBlocked(ConversationDto conversation, string userId, BlockSet blocked)
    {
        if (conversation.EventId is not null)
        {
            return false;
        }

        foreach (var participant in conversation.Participants)
        {
            if (!string.Equals(participant.UserId, userId, StringComparison.Ordinal) && blocked.Contains(participant.UserId))
            {
                return true;
            }
        }

        return false;
    }

    private static IReadOnlyList<ParticipantDto> ParticipantsOf(ConversationDto conversation)
    {
        return conversation.Participants;
    }

    private static string UserIdOf(ParticipantDto participant)
    {
        return participant.UserId;
    }
}
