using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using WineMatch.Chat.Models;
using WineMatch.Chat.Options;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed class ConversationSubService : IConversationSubService
{
    private readonly IConversationRepository _conversations;
    private readonly IChatFileRepository _files;
    private readonly IChatPreferenceRepository _preferences;
    private readonly IOptions<ChatOptions> _options;

    public ConversationSubService(IConversationRepository conversations, IChatFileRepository files, IChatPreferenceRepository preferences, IOptions<ChatOptions> options)
    {
        _conversations = conversations;
        _files = files;
        _preferences = preferences;
        _options = options;
    }

    public async Task<(RequiredConversation Chat, RemovedConversation? Expired)> StartDirectAsync(string userId, string? otherUserId, DateTimeOffset now, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(otherUserId) || otherUserId.Length > ChatLimits.UserIdMaxLength)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The chat has no valid recipient.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("userId", FieldErrorCodes.Required) } });
        }

        if (string.Equals(userId, otherUserId, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.ChatSelf, "A user cannot start a chat with themselves.");
        }

        var key = Conversation.DirectKeyOf(userId, otherUserId);
        RemovedConversation? expired = null;
        var existing = await _conversations.FindDirectAsync(key, ct);
        if (existing is not null && existing.IsExpiredAt(now))
        {
            expired = await DeleteAsync(existing.Id, ct);
            existing = null;
        }

        if (existing is null)
        {
            var created = Conversation.CreateDirect(userId, otherUserId, now, _options.Value.TemporaryLifetime);
            Participant[] participants = [Participant.Create(created.Id, userId, now), Participant.Create(created.Id, otherUserId, now)];
            if (await _conversations.TryAddAsync(created, participants, ct))
            {
                return (new RequiredConversation(created, participants), expired);
            }

            // The other user (or another tab) created it in the meantime.
            existing = await _conversations.FindDirectAsync(key, ct)
                ?? throw new InvalidOperationException($"Chat {key} was neither inserted nor found.");
        }

        return (new RequiredConversation(existing, await _conversations.ListParticipantsAsync(existing.Id, ct)), expired);
    }

    public async Task<RequiredConversation> RequireAsync(string userId, Guid conversationId, DateTimeOffset now, CancellationToken ct)
    {
        var conversation = await _conversations.FindAsync(conversationId, ct);
        if (conversation is null || conversation.IsExpiredAt(now) || conversation.ClosedAt is not null)
        {
            throw NotFound(conversationId);
        }

        var participants = await _conversations.ListParticipantsAsync(conversationId, ct);
        if (!participants.Any(p => p.UserId == userId))
        {
            throw NotFound(conversationId);
        }

        return new RequiredConversation(conversation, participants);
    }

    public async Task<ConversationView> ViewAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        var conversation = await _conversations.FindAsync(conversationId, ct) ?? throw NotFound(conversationId);
        var participants = await _conversations.ListParticipantsAsync(conversationId, ct);
        var unread = await _conversations.CountUnreadAsync(userId, [conversationId], ct);
        var hiding = await ListHidingReceiptsAsync(participants, ct);
        return conversation.ToView(ReadTimesFor(userId, participants, hiding), unread.GetValueOrDefault(conversationId));
    }

    public async Task<ConversationPage> ListAsync(string userId, PageRequest page, DateTimeOffset now, CancellationToken ct)
    {
        var (items, total) = await _conversations.ListForUserAsync(userId, now, page, ct);
        var ids = items.Select(IdOf).ToList();
        var participants = await _conversations.ListParticipantsAsync(ids, ct);
        var unread = await _conversations.CountUnreadAsync(userId, ids, ct);
        var hiding = await ListHidingReceiptsAsync(participants.Values.SelectMany(All), ct);
        var views = new List<ConversationView>();
        foreach (var conversation in items)
        {
            var visible = ReadTimesFor(userId, participants.GetValueOrDefault(conversation.Id) ?? [], hiding);
            views.Add(conversation.ToView(visible, unread.GetValueOrDefault(conversation.Id)));
        }

        return new ConversationPage(views, page.Page, page.PageSize, total);
    }

    public async Task<ApplicationTransition> RecordApplicationAsync(Conversation conversation, string senderId, bool hadApplicationMessage, DateTimeOffset now, CancellationToken ct)
    {
        await _conversations.SetLastMessageAsync(conversation.Id, now, ct);
        if (conversation.EventId is not null)
        {
            // Everybody chose to be there: no "wants to talk to you", nothing to make permanent.
            return ApplicationTransition.None;
        }

        var isStarter = string.Equals(senderId, conversation.StartedBy, StringComparison.Ordinal);
        if (isStarter)
        {
            return new ApplicationTransition(!hadApplicationMessage, false);
        }

        var becamePermanent = conversation.Status == ConversationStatus.Temporary && await _conversations.MakePermanentAsync(conversation.Id, ct);
        return new ApplicationTransition(false, becamePermanent);
    }

    public Task MarkReadAsync(Guid conversationId, string userId, DateTimeOffset now, CancellationToken ct)
    {
        return _conversations.MarkReadAsync(conversationId, userId, now, ct);
    }

    public Task<IReadOnlyList<Guid>> ListExpiredAsync(DateTimeOffset now, int limit, CancellationToken ct)
    {
        return _conversations.ListExpiredAsync(now, limit, ct);
    }

    public Task<IReadOnlyList<Guid>> ListIdsForUserAsync(string userId, CancellationToken ct)
    {
        return _conversations.ListIdsForUserAsync(userId, ct);
    }

    public async Task<RemovedConversation?> DeleteAsync(Guid conversationId, CancellationToken ct)
    {
        var participants = await _conversations.ListParticipantsAsync(conversationId, ct);
        var keys = await _files.ListKeysAsync(conversationId, ct);
        if (!await _conversations.DeleteAsync(conversationId, ct))
        {
            return null;
        }

        return new RemovedConversation(conversationId, participants.Select(UserIdOf).ToList(), keys);
    }

    private async Task<HashSet<string>> ListHidingReceiptsAsync(IEnumerable<Participant> participants, CancellationToken ct)
    {
        var saved = await _preferences.ListAsync(participants.Select(UserIdOf).ToHashSet(StringComparer.Ordinal), ct);
        return saved.Where(ChatPreferences.HidesReadReceipts).Select(ChatPreferences.UserIdOf).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>The viewer always has their own read time; the others' only when both sides share read receipts.</summary>
    private static List<Participant> ReadTimesFor(string viewerId, IReadOnlyList<Participant> participants, HashSet<string> hiding)
    {
        var visible = new List<Participant>(participants.Count);
        foreach (var participant in participants)
        {
            var isViewer = string.Equals(participant.UserId, viewerId, StringComparison.Ordinal);
            var shared = isViewer || (!hiding.Contains(viewerId) && !hiding.Contains(participant.UserId));
            visible.Add(shared ? participant : participant with { LastReadAt = null });
        }

        return visible;
    }

    private static IReadOnlyList<Participant> All(IReadOnlyList<Participant> participants)
    {
        return participants;
    }

    private static Guid IdOf(Conversation conversation)
    {
        return conversation.Id;
    }

    private static string UserIdOf(Participant participant)
    {
        return participant.UserId;
    }

    private static WineMatchException NotFound(Guid conversationId)
    {
        return new WineMatchException(ErrorCodes.ConversationNotFound, $"Chat {conversationId} not found.", StatusCodes.Status404NotFound);
    }
}
