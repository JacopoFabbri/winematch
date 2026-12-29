using Microsoft.Extensions.Options;
using WineMatch.Chat.Models;
using WineMatch.Chat.Options;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed class EventChatSubService : IEventChatSubService
{
    private readonly IEventChatRepository _eventChats;
    private readonly IConversationRepository _conversations;
    private readonly IOptions<ChatOptions> _options;

    public EventChatSubService(IEventChatRepository eventChats, IConversationRepository conversations, IOptions<ChatOptions> options)
    {
        _eventChats = eventChats;
        _conversations = conversations;
        _options = options;
    }

    public async Task<EventChatSync> SyncAsync(Guid eventId, SyncEventChatRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var organizerId = RequireOrganizer(request.OrganizerId);
        var title = CleanTitle(request.Title);
        var wanted = MembersOf(organizerId, request.UserIds ?? []);
        var chat = await _eventChats.FindAsync(eventId, ct);
        if (chat is null)
        {
            if (!request.Open || !request.Create)
            {
                return new EventChatSync(EventChatView.None, null);
            }

            var created = Conversation.CreateForEvent(eventId, organizerId, title, now);
            var first = Fit([], wanted);
            if (await _conversations.TryAddAsync(created, NewParticipants(created.Id, first, now), ct))
            {
                return new EventChatSync(new EventChatView(created.Id, first), new MembersChange(created.Id, first, []));
            }

            // Another request opened it in the meantime.
            chat = await _eventChats.FindAsync(eventId, ct)
                ?? throw new InvalidOperationException($"The chat of event {eventId} was neither inserted nor found.");
        }

        return await UpdateAsync(chat, title, wanted, request.Open, now, ct);
    }

    public async Task<Guid?> FindIdAsync(Guid eventId, CancellationToken ct)
    {
        return (await _eventChats.FindAsync(eventId, ct))?.Id;
    }

    public Task<IReadOnlyList<Guid>> ListTouchedByAsync(string userId, CancellationToken ct)
    {
        return _eventChats.ListTouchedByAsync(userId, ct);
    }

    public async Task<MembersChange> EraseAsync(Guid conversationId, string userId, CancellationToken ct)
    {
        var audience = UserIdsOf(await _conversations.ListParticipantsAsync(conversationId, ct));
        var keys = await _eventChats.EraseUserAsync(conversationId, userId, ct);
        return new MembersChange(conversationId, audience, keys);
    }

    private async Task<EventChatSync> UpdateAsync(Conversation chat, string? title, List<string> wanted, bool open, DateTimeOffset now, CancellationToken ct)
    {
        var current = UserIdsOf(await _conversations.ListParticipantsAsync(chat.Id, ct));
        var isOpen = chat.ClosedAt is null;
        var changed = isOpen != open || !string.Equals(chat.Title, title, StringComparison.Ordinal);
        if (changed)
        {
            await _eventChats.UpdateAsync(chat.Id, title, open ? null : chat.ClosedAt ?? now, ct);
        }

        if (!open)
        {
            return new EventChatSync(EventChatView.None, changed ? new MembersChange(chat.Id, current, []) : null);
        }

        var next = Fit(current, wanted);
        var entered = next.Except(current, StringComparer.Ordinal).ToList();
        var left = current.Except(next, StringComparer.Ordinal).ToList();
        if (entered.Count > 0 || left.Count > 0)
        {
            await _eventChats.ChangeParticipantsAsync(chat.Id, NewParticipants(chat.Id, entered, now), left, ct);
            changed = true;
        }

        return new EventChatSync(new EventChatView(chat.Id, next), changed ? new MembersChange(chat.Id, [.. next, .. left], []) : null);
    }

    /// <summary>Who is already in stays in, as long as they still take part; the free places go in the order asked.</summary>
    private List<string> Fit(List<string> current, List<string> wanted)
    {
        var places = _options.Value.MaxEventParticipants;
        var members = wanted.Intersect(current, StringComparer.Ordinal).Take(places).ToList();
        foreach (var userId in wanted)
        {
            if (members.Count >= places)
            {
                break;
            }

            if (!members.Contains(userId, StringComparer.Ordinal))
            {
                members.Add(userId);
            }
        }

        return members;
    }

    private static List<string> MembersOf(string organizerId, IReadOnlyList<string> userIds)
    {
        var members = new List<string> { organizerId };
        foreach (var userId in userIds)
        {
            if (!string.IsNullOrWhiteSpace(userId) && userId.Length <= ChatLimits.UserIdMaxLength && !members.Contains(userId, StringComparer.Ordinal))
            {
                members.Add(userId);
            }
        }

        return members;
    }

    private static List<Participant> NewParticipants(Guid conversationId, List<string> userIds, DateTimeOffset now)
    {
        var participants = new List<Participant>(userIds.Count);
        foreach (var userId in userIds)
        {
            participants.Add(Participant.Create(conversationId, userId, now));
        }

        return participants;
    }

    private static List<string> UserIdsOf(IReadOnlyList<Participant> participants)
    {
        return participants.Select(UserIdOf).ToList();
    }

    private static string UserIdOf(Participant participant)
    {
        return participant.UserId;
    }

    private static string? CleanTitle(string? title)
    {
        var text = title?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        return text.Length <= ChatLimits.TitleMaxLength ? text : text[..ChatLimits.TitleMaxLength];
    }

    private static string RequireOrganizer(string? organizerId)
    {
        if (string.IsNullOrWhiteSpace(organizerId) || organizerId.Length > ChatLimits.UserIdMaxLength)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The chat of an event needs its organizer.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("organizerId", FieldErrorCodes.Required) } });
        }

        return organizerId;
    }
}
