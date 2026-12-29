using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;
using WineMatch.Events.SubServices.INT;

namespace WineMatch.Events.Services.IMPL;

public sealed class EventGuestService : IEventGuestService
{
    private readonly IEventAccessSubService _access;
    private readonly IEventGuestSubService _guests;
    private readonly IEventStoreSubService _store;
    private readonly IEventMessagesSubService _messages;
    private readonly TimeProvider _time;

    public EventGuestService(
        IEventAccessSubService access,
        IEventGuestSubService guests,
        IEventStoreSubService store,
        IEventMessagesSubService messages,
        TimeProvider time)
    {
        _access = access;
        _guests = guests;
        _store = store;
        _messages = messages;
        _time = time;
    }

    public async Task<InviteResult> InviteAsync(Guid eventId, string inviterId, InviteRequest request, CancellationToken ct)
    {
        var state = await _access.RequireVisibleAsync(eventId, inviterId, ct);
        var invitation = await _guests.InviteAsync(state, inviterId, request, _time.GetUtcNow(), ct);
        if (invitation is null)
        {
            return new InviteResult(false);
        }

        await _messages.InvitedAsync(state.Event, invitation, ct);
        return new InviteResult(true);
    }

    public async Task<EventView> AnswerAsync(Guid eventId, string userId, AnswerRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var state = await _access.RequireVisibleAsync(eventId, userId, ct);
        var response = await _guests.AnswerAsync(state, userId, request, now, ct);
        if (response is not null)
        {
            await _messages.AnsweredAsync(state.Event, userId, response.Answer, now, ct);
        }

        return await _store.ToViewAsync(state.Event, userId, ct);
    }

    public async Task<EventView> ClearAnswerAsync(Guid eventId, string userId, CancellationToken ct)
    {
        var state = await _access.RequireVisibleAsync(eventId, userId, ct);
        if (await _guests.ClearAnswerAsync(state, userId, ct))
        {
            await _messages.AnsweredAsync(state.Event, userId, null, _time.GetUtcNow(), ct);
        }

        return await _store.ToViewAsync(state.Event, userId, ct);
    }

    public async Task<GuestList> ListGuestsAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        var state = await _access.RequireVisibleAsync(eventId, viewerId, ct);
        return await _guests.ListGuestsAsync(state, viewerId, ct);
    }

    public async Task<EventChatMembers> ListChatMembersAsync(Guid eventId, CancellationToken ct)
    {
        return await _guests.ListChatMembersAsync(await _access.RequireAsync(eventId, ct), ct);
    }

    public async Task<InvitationPage> ListReceivedAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var request = PageRequest.Create(page, pageSize);
        var (invitations, total) = await _guests.ListReceivedAsync(userId, request, ct);
        var items = new List<InvitationView>(invitations.Count);
        foreach (var invitation in invitations)
        {
            var state = await _access.RequireVisibleAsync(invitation.EventId, userId, ct);
            items.Add(new InvitationView(await _store.ToViewAsync(state.Event, userId, ct), invitation.InviterId, invitation.Source.ToString(), invitation.CreatedAt));
        }

        return new InvitationPage(items, request.Page, request.PageSize, total);
    }

    public async Task<IReadOnlyList<EventView>> ListInvitableAsync(string userId, CancellationToken ct)
    {
        var items = await _store.ListInvitableAsync(userId, _time.GetUtcNow(), ct);
        return await _store.ToViewsAsync(items, userId, ct);
    }

    public async Task<IReadOnlyList<EventView>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, int? limit, CancellationToken ct)
    {
        var items = await _store.ListForPoolAsync(userId, countryCode, cityOsmId, limit, _time.GetUtcNow(), ct);
        return await _store.ToViewsAsync(items, userId, ct);
    }

    public Task MarkPoolSeenAsync(string userId, MarkPoolSeenRequest request, CancellationToken ct)
    {
        return _store.MarkPoolSeenAsync(userId, request, _time.GetUtcNow(), ct);
    }
}
