using Microsoft.EntityFrameworkCore;
using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Events.Repositories.IMPL;

public sealed class PostgresEventGuestRepository : IEventGuestRepository
{
    private readonly EventsDbContext _db;

    public PostgresEventGuestRepository(EventsDbContext db)
    {
        _db = db;
    }

    public Task<EventInvitation?> GetInvitationAsync(Guid eventId, string userId, CancellationToken ct)
    {
        return _db.Invitations.AsNoTracking().FirstOrDefaultAsync(i => i.EventId == eventId && i.InviteeId == userId, ct);
    }

    public Task<bool> TryInviteAsync(EventInvitation invitation, CancellationToken ct)
    {
        return _db.TryInsertAsync(invitation, ct);
    }

    public Task<EventResponse?> GetResponseAsync(Guid eventId, string userId, CancellationToken ct)
    {
        return _db.Responses.AsNoTracking().FirstOrDefaultAsync(r => r.EventId == eventId && r.UserId == userId, ct);
    }

    public Task SaveResponseAsync(EventResponse response, CancellationToken ct)
    {
        return _db.UpsertAsync(
            response,
            c => _db.Responses
                .Where(r => r.EventId == response.EventId && r.UserId == response.UserId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Answer, response.Answer).SetProperty(r => r.AnsweredAt, response.AnsweredAt), c),
            ct);
    }

    public async Task<bool> DeleteResponseAsync(Guid eventId, string userId, CancellationToken ct)
    {
        return await _db.Responses.Where(r => r.EventId == eventId && r.UserId == userId).ExecuteDeleteAsync(ct) == 1;
    }

    public async Task<IReadOnlyList<EventInvitation>> ListInvitationsAsync(Guid eventId, CancellationToken ct)
    {
        return await _db.Invitations.AsNoTracking().Where(i => i.EventId == eventId).OrderBy(i => i.CreatedAt).ThenBy(i => i.InviteeId).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<EventResponse>> ListResponsesAsync(Guid eventId, CancellationToken ct)
    {
        return await _db.Responses.AsNoTracking().Where(r => r.EventId == eventId).OrderBy(r => r.AnsweredAt).ThenBy(r => r.UserId).ToListAsync(ct);
    }

    public async Task<(IReadOnlyList<EventInvitation> Items, int Total)> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var query = _db.Invitations.AsNoTracking().Where(i => i.InviteeId == userId && i.Source == InvitationSource.Forward);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(i => i.CreatedAt).ThenBy(i => i.EventId).Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return (items, total);
    }
}
