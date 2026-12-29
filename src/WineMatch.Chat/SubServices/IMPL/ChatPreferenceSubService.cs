using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed class ChatPreferenceSubService : IChatPreferenceSubService
{
    private readonly IChatPreferenceRepository _preferences;

    public ChatPreferenceSubService(IChatPreferenceRepository preferences)
    {
        _preferences = preferences;
    }

    public async Task<ChatPreferencesView> GetAsync(string userId, CancellationToken ct)
    {
        var saved = await _preferences.ListAsync([userId], ct);
        return ChatPreferences.ToView(saved.Count == 0 ? null : saved[0]);
    }

    public async Task<ChatPreferencesView> SaveAsync(string userId, SaveChatPreferencesRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var problems = new List<FieldProblem>();
        if (request.ReadReceipts is null)
        {
            problems.Add(FieldProblem.Create("readReceipts", FieldErrorCodes.Required));
        }

        if (request.TypingIndicators is null)
        {
            problems.Add(FieldProblem.Create("typingIndicators", FieldErrorCodes.Required));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The chat preferences have missing fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        var preferences = ChatPreferences.Create(userId, request.ReadReceipts!.Value, request.TypingIndicators!.Value, now);
        await _preferences.SaveAsync(preferences, ct);
        return ChatPreferences.ToView(preferences);
    }

    public async Task<IReadOnlyList<string>> ReadAudienceAsync(RequiredConversation chat, string readerId, CancellationToken ct)
    {
        var saved = await _preferences.ListAsync(chat.ParticipantIds, ct);
        var hiding = saved.Where(ChatPreferences.HidesReadReceipts).Select(ChatPreferences.UserIdOf).ToHashSet(StringComparer.Ordinal);
        return [readerId, .. OthersSharing(chat, readerId, hiding)];
    }

    public async Task<IReadOnlyList<string>> TypingAudienceAsync(RequiredConversation chat, string userId, CancellationToken ct)
    {
        var saved = await _preferences.ListAsync(chat.ParticipantIds, ct);
        return OthersSharing(chat, userId, saved.Where(ChatPreferences.HidesTyping).Select(ChatPreferences.UserIdOf).ToHashSet(StringComparer.Ordinal));
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _preferences.DeleteUserAsync(userId, ct);
    }

    private static List<string> OthersSharing(RequiredConversation chat, string userId, HashSet<string> hiding)
    {
        var others = new List<string>();
        if (hiding.Contains(userId))
        {
            return others;
        }

        foreach (var participant in chat.ParticipantIds)
        {
            if (!string.Equals(participant, userId, StringComparison.Ordinal) && !hiding.Contains(participant))
            {
                others.Add(participant);
            }
        }

        return others;
    }
}
