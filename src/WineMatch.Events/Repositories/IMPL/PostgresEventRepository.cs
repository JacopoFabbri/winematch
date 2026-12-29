using Microsoft.EntityFrameworkCore;
using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Events.Repositories.IMPL;

public sealed class PostgresEventRepository : IEventRepository
{
    private readonly EventsDbContext _db;

    public PostgresEventRepository(EventsDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(SocialEvent item, IReadOnlyList<EventPhoto> photos, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => AddInTransactionAsync(item, photos, c), ct);
    }

    public Task<SocialEvent?> GetAsync(Guid eventId, CancellationToken ct)
    {
        return _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId, ct);
    }

    public async Task<bool> UpdateAsync(SocialEvent item, CancellationToken ct)
    {
        var updated = await _db.Events
            .Where(e => e.Id == item.Id && e.OrganizerId == item.OrganizerId)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(e => e.Title, item.Title)
                    .SetProperty(e => e.Description, item.Description)
                    .SetProperty(e => e.StartsAt, item.StartsAt)
                    .SetProperty(e => e.EndsAt, item.EndsAt)
                    .SetProperty(e => e.ActiveUntil, item.ActiveUntil)
                    .SetProperty(e => e.Visibility, item.Visibility)
                    .SetProperty(e => e.CityOsmId, item.CityOsmId)
                    .SetProperty(e => e.CityName, item.CityName)
                    .SetProperty(e => e.CountryCode, item.CountryCode)
                    .SetProperty(e => e.PlaceId, item.PlaceId)
                    .SetProperty(e => e.PlaceName, item.PlaceName)
                    .SetProperty(e => e.PlaceCity, item.PlaceCity)
                    .SetProperty(e => e.PlaceCountryCode, item.PlaceCountryCode)
                    .SetProperty(e => e.PlaceLatitude, item.PlaceLatitude)
                    .SetProperty(e => e.PlaceLongitude, item.PlaceLongitude)
                    .SetProperty(e => e.AnswersEnabled, item.AnswersEnabled)
                    .SetProperty(e => e.GuestListVisible, item.GuestListVisible)
                    .SetProperty(e => e.GuestsCanInvite, item.GuestsCanInvite)
                    .SetProperty(e => e.GroupChat, item.GroupChat)
                    .SetProperty(e => e.SourceUrl, item.SourceUrl)
                    .SetProperty(e => e.UpdatedAt, item.UpdatedAt),
                ct);
        return updated == 1;
    }

    public async Task<IReadOnlyList<Guid>?> DeleteAsync(Guid eventId, string organizerId, CancellationToken ct)
    {
        var photoIds = await _db.Photos.Where(p => p.EventId == eventId).Select(p => p.PhotoId).ToListAsync(ct);
        var deleted = await _db.Events.Where(e => e.Id == eventId && e.OrganizerId == organizerId).ExecuteDeleteAsync(ct);
        return deleted == 1 ? photoIds : null;
    }

    public async Task<IReadOnlyList<EventPhoto>> ListPhotosAsync(IReadOnlyList<Guid> eventIds, CancellationToken ct)
    {
        return await _db.Photos.AsNoTracking().Where(p => eventIds.Contains(p.EventId)).OrderBy(p => p.Position).ThenBy(p => p.PhotoId).ToListAsync(ct);
    }

    public Task<bool> TryAddPhotoAsync(Guid eventId, EventPhotoRef photo, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => AddPhotoInTransactionAsync(eventId, photo, c), ct);
    }

    public Task<bool> TryDeletePhotoAsync(Guid eventId, Guid photoId, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => DeletePhotoInTransactionAsync(eventId, photoId, c), ct);
    }

    public async Task<IReadOnlyList<EventStats>> ListStatsAsync(IReadOnlyList<Guid> eventIds, string viewerId, CancellationToken ct)
    {
        return await _db.Events
            .Where(e => eventIds.Contains(e.Id))
            .Select(e => new EventStats(
                e.Id,
                _db.Responses.Count(r => r.EventId == e.Id && r.Answer == EventAnswer.Going),
                _db.Responses.Count(r => r.EventId == e.Id && r.Answer == EventAnswer.Maybe),
                _db.Responses.Count(r => r.EventId == e.Id && r.Answer == EventAnswer.NotGoing),
                _db.Invitations.Count(i => i.EventId == e.Id),
                _db.Comments.Count(c => c.EventId == e.Id),
                _db.Responses.Where(r => r.EventId == e.Id && r.UserId == viewerId).Select(r => (EventAnswer?)r.Answer).FirstOrDefault(),
                _db.Invitations.Where(i => i.EventId == e.Id && i.InviteeId == viewerId).Select(i => i.InviterId).FirstOrDefault()))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SocialEvent>> SearchAsync(EventSearch search, DateTimeOffset now, CancellationToken ct)
    {
        return await SearchQuery(search, now).Take(search.Limit).ToListAsync(ct);
    }

    public async Task<(IReadOnlyList<SocialEvent> Items, int Total)> ListByOrganizerAsync(string organizerId, string viewerId, PageRequest page, CancellationToken ct)
    {
        var query = _db.Events.AsNoTracking().Where(e => e.OrganizerId == organizerId);
        if (organizerId != viewerId)
        {
            query = query.Where(e => e.Visibility == EventVisibility.Public || _db.Invitations.Any(i => i.EventId == e.Id && i.InviteeId == viewerId));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(e => e.StartsAt).ThenByDescending(e => e.Id).Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyList<SocialEvent>> ListInvitableAsync(string userId, DateTimeOffset now, int limit, CancellationToken ct)
    {
        return await _db.Events.AsNoTracking()
            .Where(e => e.ActiveUntil >= now)
            .Where(e => e.OrganizerId == userId
                || (e.Visibility == EventVisibility.Public && (_db.Responses.Any(r => r.EventId == e.Id && r.UserId == userId && r.Answer != EventAnswer.NotGoing) || _db.Invitations.Any(i => i.EventId == e.Id && i.InviteeId == userId)))
                || (e.GuestsCanInvite && _db.Invitations.Any(i => i.EventId == e.Id && i.InviteeId == userId)))
            .OrderBy(e => e.StartsAt)
            .ThenBy(e => e.Id)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SocialEvent>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, DateTimeOffset now, int limit, CancellationToken ct)
    {
        var query = _db.Events.AsNoTracking()
            .Where(e => e.Visibility == EventVisibility.Public && e.ActiveUntil >= now && e.OrganizerId != userId)
            .Where(e => !_db.PoolSeen.Any(s => s.EventId == e.Id && s.UserId == userId))
            .Where(e => !_db.Responses.Any(r => r.EventId == e.Id && r.UserId == userId))
            .Where(e => !_db.Invitations.Any(i => i.EventId == e.Id && i.InviteeId == userId));
        if (countryCode is not null)
        {
            query = query.Where(e => e.CountryCode == countryCode);
        }

        if (cityOsmId is not null)
        {
            query = query.Where(e => e.CityOsmId == cityOsmId);
        }

        return await query.OrderBy(e => e.StartsAt).ThenBy(e => e.Id).Take(limit).ToListAsync(ct);
    }

    public async Task MarkPoolSeenAsync(string userId, IReadOnlyList<Guid> eventIds, DateTimeOffset now, CancellationToken ct)
    {
        var existing = await _db.Events.Where(e => eventIds.Contains(e.Id)).Select(e => e.Id).ToListAsync(ct);
        foreach (var eventId in existing)
        {
            // A repeated mark is "already there"; a deleted event was filtered just above.
            await _db.TryInsertAsync(PoolEventSeen.Create(userId, eventId, now), ct);
        }
    }

    public async Task<DeletedUserEvents> DeleteUserAsync(string userId, CancellationToken ct)
    {
        var photos = await _db.Photos.Where(p => _db.Events.Any(e => e.Id == p.EventId && e.OrganizerId == userId)).Select(p => new DeletedEventPhoto(p.EventId, p.PhotoId)).ToListAsync(ct);
        var invitations = await _db.Invitations.Where(i => i.InviteeId == userId).ExecuteDeleteAsync(ct);
        var answers = await _db.Responses.Where(r => r.UserId == userId).ExecuteDeleteAsync(ct);
        var seen = await _db.PoolSeen.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
        var events = await _db.Events.Where(e => e.OrganizerId == userId).ExecuteDeleteAsync(ct);
        return new DeletedUserEvents(events, invitations, answers, seen, photos);
    }

    /// <summary>Upcoming public events, soonest first; <c>To</c> is the last day included (UTC days).</summary>
    internal IQueryable<SocialEvent> SearchQuery(EventSearch search, DateTimeOffset now)
    {
        var query = _db.Events.AsNoTracking().Where(e => e.Visibility == EventVisibility.Public && e.ActiveUntil >= now);
        if (search.CountryCode is not null)
        {
            query = query.Where(e => e.CountryCode == search.CountryCode);
        }

        if (search.CityOsmId is not null)
        {
            query = query.Where(e => e.CityOsmId == search.CityOsmId);
        }

        if (search.From is { } from)
        {
            var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(e => e.ActiveUntil >= start);
        }

        if (search.To is { } to)
        {
            var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(e => e.StartsAt < end);
        }

        if (search.After is { } after)
        {
            query = query.Where(e => EF.Functions.GreaterThan(ValueTuple.Create(e.StartsAt, e.Id), ValueTuple.Create(after.At, after.Id)));
        }

        return query.OrderBy(e => e.StartsAt).ThenBy(e => e.Id);
    }

    private async Task<bool> AddInTransactionAsync(SocialEvent item, IReadOnlyList<EventPhoto> photos, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        if (await _db.Events.AnyAsync(e => e.Id == item.Id, ct))
        {
            return false;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        _db.Events.Add(item);
        _db.Photos.AddRange(photos);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // The same event sent twice at once: the other call created it.
            _db.ChangeTracker.Clear();
            return false;
        }

        await transaction.CommitAsync(ct);
        _db.ChangeTracker.Clear();
        return true;
    }

    private async Task<bool> AddPhotoInTransactionAsync(Guid eventId, EventPhotoRef photo, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var positions = await _db.Photos.Where(p => p.EventId == eventId).Select(p => p.Position).ToListAsync(ct);
        if (positions.Count >= SocialEvent.MaxPhotos)
        {
            return false;
        }

        _db.Photos.Add(EventPhoto.Create(eventId, photo, positions.Count == 0 ? 0 : positions.Max() + 1));
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        _db.ChangeTracker.Clear();
        return true;
    }

    private async Task<bool> DeletePhotoInTransactionAsync(Guid eventId, Guid photoId, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var count = await _db.Photos.CountAsync(p => p.EventId == eventId, ct);
        if (count <= 1)
        {
            return false;
        }

        var deleted = await _db.Photos.Where(p => p.EventId == eventId && p.PhotoId == photoId).ExecuteDeleteAsync(ct);
        await transaction.CommitAsync(ct);
        return deleted == 1;
    }
}
