using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;
using WineMatch.Events.SubServices.INT;

namespace WineMatch.Events.SubServices.IMPL;

public sealed class EventAccessSubService : IEventAccessSubService
{
    private readonly IEventRepository _events;
    private readonly IEventGuestRepository _guests;

    public EventAccessSubService(IEventRepository events, IEventGuestRepository guests)
    {
        _events = events;
        _guests = guests;
    }

    public async Task<ViewerState> RequireVisibleAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        var item = await _events.GetAsync(eventId, ct) ?? throw EventErrors.NotFound(eventId);
        var invitation = await _guests.GetInvitationAsync(eventId, viewerId, ct);
        if (!EventRules.CanSee(item, viewerId, invitation is not null))
        {
            throw EventErrors.NotFound(eventId);
        }

        var response = await _guests.GetResponseAsync(eventId, viewerId, ct);
        return new ViewerState(item, invitation, response);
    }

    public async Task<SocialEvent> RequireAsync(Guid eventId, CancellationToken ct)
    {
        return await _events.GetAsync(eventId, ct) ?? throw EventErrors.NotFound(eventId);
    }

    public async Task<SocialEvent> RequireOrganizerAsync(Guid eventId, string userId, CancellationToken ct)
    {
        var item = await _events.GetAsync(eventId, ct);
        if (item is null || !item.IsOrganizer(userId))
        {
            throw EventErrors.NotFound(eventId);
        }

        return item;
    }
}
