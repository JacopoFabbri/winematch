using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;
using WineMatch.Events.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Events.SubServices.IMPL;

public sealed class EventGuestSubService : IEventGuestSubService
{
    private readonly IEventGuestRepository _guests;

    public EventGuestSubService(IEventGuestRepository guests)
    {
        _guests = guests;
    }

    public async Task<EventInvitation?> InviteAsync(ViewerState inviter, string inviterId, InviteRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var inviteeId = request.InviteeId?.Trim();
        var problems = new List<FieldProblem>();
        if (string.IsNullOrEmpty(inviteeId) || inviteeId.Length > SocialEvent.UserIdMaxLength || string.Equals(inviteeId, inviterId, StringComparison.Ordinal))
        {
            problems.Add(FieldProblem.Create("inviteeId", FieldErrorCodes.InvalidFormat));
        }

        if (!Enum.TryParse<InvitationSource>(request.Source, ignoreCase: false, out var source) || !Enum.IsDefined(source))
        {
            problems.Add(FieldProblem.Create("source", FieldErrorCodes.InvalidFormat));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The invitation is not valid.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        var item = inviter.Event;
        if (!EventRules.CanInvite(item, inviterId, inviter.IsInvited))
        {
            throw new WineMatchException(ErrorCodes.EventInviteForbidden, $"{inviterId} may not invite to event {item.Id}.", StatusCodes.Status403Forbidden);
        }

        if (item.IsOrganizer(inviteeId!))
        {
            return null;
        }

        var invitation = EventInvitation.Create(item.Id, inviteeId!, inviterId, source, now);
        return await _guests.TryInviteAsync(invitation, ct) ? invitation : null;
    }

    public async Task<EventResponse?> AnswerAsync(ViewerState state, string userId, AnswerRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var item = state.Event;
        if (!item.AnswersEnabled)
        {
            throw new WineMatchException(ErrorCodes.EventAnswersDisabled, $"Event {item.Id} takes no answers.", StatusCodes.Status409Conflict);
        }

        if (item.IsOrganizer(userId))
        {
            throw new WineMatchException(ErrorCodes.Forbidden, "The organizer does not answer their own event.", StatusCodes.Status403Forbidden);
        }

        if (!Enum.TryParse<EventAnswer>(request.Answer, ignoreCase: false, out var answer) || !Enum.IsDefined(answer))
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "Unknown answer.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("answer", FieldErrorCodes.InvalidFormat) } });
        }

        if (state.Response?.Answer == answer)
        {
            return null;
        }

        var response = EventResponse.Create(item.Id, userId, answer, now);
        await _guests.SaveResponseAsync(response, ct);
        return response;
    }

    public Task<bool> ClearAnswerAsync(ViewerState state, string userId, CancellationToken ct)
    {
        return state.Response is null ? Task.FromResult(false) : _guests.DeleteResponseAsync(state.Event.Id, userId, ct);
    }

    public async Task<EventChatMembers> ListChatMembersAsync(SocialEvent item, CancellationToken ct)
    {
        var invited = new HashSet<string>(StringComparer.Ordinal);
        foreach (var invitation in await _guests.ListInvitationsAsync(item.Id, ct))
        {
            invited.Add(invitation.InviteeId);
        }

        var members = new List<string>();
        foreach (var response in await _guests.ListResponsesAsync(item.Id, ct))
        {
            // An event turned private after the answer is no longer seen by who was not invited.
            if (response.Answer == EventAnswer.Going && EventRules.CanSee(item, response.UserId, invited.Contains(response.UserId)))
            {
                members.Add(response.UserId);
            }
        }

        return new EventChatMembers(item.OrganizerId, item.Title, item.AnswersEnabled && item.GroupChat, members);
    }

    public async Task<GuestList> ListGuestsAsync(ViewerState state, string viewerId, CancellationToken ct)
    {
        var item = state.Event;
        var allowed = item.IsOrganizer(viewerId) || (item.GuestListVisible && (state.IsInvited || state.Response is not null));
        if (!allowed)
        {
            throw new WineMatchException(ErrorCodes.EventGuestsPrivate, $"The guests of event {item.Id} are not visible to {viewerId}.", StatusCodes.Status403Forbidden);
        }

        var invitations = await _guests.ListInvitationsAsync(item.Id, ct);
        var responses = await _guests.ListResponsesAsync(item.Id, ct);
        var answers = new Dictionary<string, EventAnswer>(StringComparer.Ordinal);
        foreach (var response in responses)
        {
            answers[response.UserId] = response.Answer;
        }

        var invited = new HashSet<string>(StringComparer.Ordinal);
        var guests = new List<GuestView>(invitations.Count + responses.Count);
        foreach (var invitation in invitations)
        {
            invited.Add(invitation.InviteeId);
            guests.Add(new GuestView(invitation.InviteeId, AnswerOf(answers, invitation.InviteeId), invitation.InviterId));
        }

        foreach (var response in responses)
        {
            if (!invited.Contains(response.UserId))
            {
                guests.Add(new GuestView(response.UserId, response.Answer.ToString(), null));
            }
        }

        return new GuestList(guests);
    }

    public Task<(IReadOnlyList<EventInvitation> Items, int Total)> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct)
    {
        return _guests.ListReceivedAsync(userId, page, ct);
    }

    private static string? AnswerOf(Dictionary<string, EventAnswer> answers, string userId)
    {
        return answers.TryGetValue(userId, out var answer) ? answer.ToString() : null;
    }
}
