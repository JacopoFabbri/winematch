using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Moderation;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class ReportedContentSubService : IReportedContentSubService
{
    /// <summary>The limit of Profiles: a longer text (an event description) is cut, not refused.</summary>
    private const int ExcerptMaxLength = 2000;

    private readonly IProfilesClient _profiles;
    private readonly ISocialClient _social;
    private readonly IEventsClient _events;
    private readonly IChatClient _chat;

    public ReportedContentSubService(IProfilesClient profiles, ISocialClient social, IEventsClient events, IChatClient chat)
    {
        _profiles = profiles;
        _social = social;
        _events = events;
        _chat = chat;
    }

    public async Task<ReportedContent> ReadAsync(string reporterId, string targetType, string? targetId, string? parentId, CancellationToken ct)
    {
        switch (targetType)
        {
            case "Profile":
                var profile = await _profiles.GetAsync(RequiredText("targetId", targetId), ct);
                return new ReportedContent(profile.UserId, null, profile.UserId, Excerpt(profile.DisplayName, profile.Bio));
            case "ProfilePhoto":
                var photo = await _profiles.GetPhotoOwnerAsync(RequiredId("targetId", targetId), ct);
                return new ReportedContent(photo.PhotoId.ToString("D"), null, photo.UserId, null);
            case "Post":
                var post = await _social.GetPostAsync(RequiredId("targetId", targetId), reporterId, ct);
                return new ReportedContent(post.Id.ToString("D"), null, post.AuthorId, Excerpt(post.Text));
            case "PostComment":
                var comment = await _social.GetCommentAsync(RequiredId("parentId", parentId), RequiredId("targetId", targetId), reporterId, ct);
                return new ReportedContent(comment.Id.ToString("D"), comment.PostId.ToString("D"), comment.AuthorId, Excerpt(comment.Text));
            case "Event":
                var item = await _events.GetAsync(RequiredId("targetId", targetId), reporterId, ct);
                return new ReportedContent(item.Id.ToString("D"), null, item.OrganizerId, Excerpt(item.Title, item.Description));
            case "EventComment":
                var reply = await _events.GetCommentAsync(RequiredId("parentId", parentId), RequiredId("targetId", targetId), reporterId, ct);
                return new ReportedContent(reply.Id.ToString("D"), reply.EventId.ToString("D"), reply.AuthorId, Excerpt(reply.Text));
            case "Chat":
                var chatId = RequiredId("targetId", targetId);
                return new ReportedContent(chatId.ToString("D"), null, await ReportedParticipantAsync(reporterId, chatId, parentId, ct), null);
            default:
                throw Invalid("targetType", FieldErrorCodes.InvalidFormat);
        }
    }

    /// <summary>
    /// The other person of a direct chat. In the chat of an event the reporter says who (<c>parentId</c>), also someone
    /// who already left it.
    /// </summary>
    private async Task<string> ReportedParticipantAsync(string reporterId, Guid chatId, string? parentId, CancellationToken ct)
    {
        var chat = await _chat.GetAsync(reporterId, chatId, ct);
        if (chat.Conversation.EventId is not null)
        {
            var reported = await _profiles.GetAsync(RequiredText("parentId", parentId), ct);
            return string.Equals(reported.UserId, reporterId, StringComparison.Ordinal) ? throw Invalid("parentId", FieldErrorCodes.InvalidFormat) : reported.UserId;
        }

        foreach (var participant in chat.Conversation.Participants)
        {
            if (!string.Equals(participant.UserId, reporterId, StringComparison.Ordinal))
            {
                return participant.UserId;
            }
        }

        throw new WineMatchException(ErrorCodes.ConversationNotFound, $"Chat {chatId} has nobody else.", StatusCodes.Status404NotFound);
    }

    private static string? Excerpt(params string?[] texts)
    {
        var text = string.Join('\n', texts.Where(HasText));
        if (text.Length == 0)
        {
            return null;
        }

        if (text.Length <= ExcerptMaxLength)
        {
            return text;
        }

        // Never half of an emoji: PostgreSQL refuses a lone surrogate.
        var length = char.IsHighSurrogate(text[ExcerptMaxLength - 1]) ? ExcerptMaxLength - 1 : ExcerptMaxLength;
        return text[..length];
    }

    private static bool HasText(string? text)
    {
        return !string.IsNullOrWhiteSpace(text);
    }

    private static string RequiredText(string key, string? value)
    {
        return HasText(value) ? value! : throw Invalid(key, FieldErrorCodes.Required);
    }

    private static Guid RequiredId(string key, string? value)
    {
        return Guid.TryParse(RequiredText(key, value), out var id) ? id : throw Invalid(key, FieldErrorCodes.InvalidFormat);
    }

    private static WineMatchException Invalid(string key, string code)
    {
        return new WineMatchException(
            ErrorCodes.ValidationFailed,
            "The report has invalid fields.",
            extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create(key, code) } });
    }
}
