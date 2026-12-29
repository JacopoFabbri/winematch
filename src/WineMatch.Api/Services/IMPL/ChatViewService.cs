using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.Services.IMPL;

public sealed class ChatViewService : IChatViewService
{
    private readonly IChatClient _chat;
    private readonly IDisplayNameSubService _names;
    private readonly IChatV1Mapper _mapper;

    public ChatViewService(IChatClient chat, IDisplayNameSubService names, IChatV1Mapper mapper)
    {
        _chat = chat;
        _names = names;
        _mapper = mapper;
    }

    public async Task<ChatPageResult> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var chats = await _chat.ListAsync(userId, page, pageSize, ct);
        var names = await _names.GetAsync(chats.Items.SelectMany(ParticipantsOf).Select(UserIdOf).ToList(), ct);
        List<ChatResult> items = [];
        foreach (var conversation in chats.Items)
        {
            items.Add(_mapper.ToChat(conversation, names));
        }

        return new ChatPageResult(items, chats.Page, chats.PageSize, chats.Total);
    }

    public async Task<ChatDetailResult> StartAsync(string userId, StartChatV1Request request, CancellationToken ct)
    {
        return await DetailAsync(await _chat.StartAsync(userId, new StartConversationDto(request.UserId), ct), ct);
    }

    public async Task<ChatDetailResult> GetAsync(string userId, Guid chatId, CancellationToken ct)
    {
        return await DetailAsync(await _chat.GetAsync(userId, chatId, ct), ct);
    }

    public async Task<SentChatMessageResult> SendAsync(string userId, Guid chatId, SendChatMessageV1Request request, CancellationToken ct)
    {
        var sent = await _chat.SendAsync(userId, chatId, _mapper.ToSend(request), ct);
        var names = await _names.GetAsync(sent.Conversation.Participants.Select(UserIdOf).ToList(), ct);
        return new SentChatMessageResult(sent.Seq, sent.SentAt, _mapper.ToChat(sent.Conversation, names));
    }

    private async Task<ChatDetailResult> DetailAsync(ConversationDetailDto detail, CancellationToken ct)
    {
        var names = await _names.GetAsync(detail.Conversation.Participants.Select(UserIdOf).ToList(), ct);
        var events = (detail.Events ?? []).Select(_mapper.ToEvent).ToList();
        return new ChatDetailResult(_mapper.ToChat(detail.Conversation, names), detail.Devices.Select(_mapper.ToDevice).ToList(), events);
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
