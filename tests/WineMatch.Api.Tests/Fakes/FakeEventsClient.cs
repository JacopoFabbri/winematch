using System.Text.Json;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Social;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>
/// Events in memory with the visibility and invitation rules of the Events service (public: everyone; private: the
/// organizer and the guests), failing with the codes it answers.
/// </summary>
public sealed class FakeEventsClient : IEventsClient
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly Lock _gate = new();
    private readonly List<EventCommentDto> _comments = [];
    private readonly Dictionary<Guid, EventDto> _events = [];
    private readonly List<(Guid EventId, string InviteeId, string InviterId, string Source)> _invitations = [];
    private readonly HashSet<(string UserId, Guid EventId)> _poolSeen = [];
    private readonly List<(Guid EventId, string UserId, string? Answer)> _answers = [];

    /// <summary>The next create fails as Events would for invalid fields.</summary>
    public bool FailNextCreate { get; set; }

    public IReadOnlyList<(Guid EventId, string InviteeId, string InviterId, string Source)> Invitations
    {
        get
        {
            lock (_gate)
            {
                return [.. _invitations];
            }
        }
    }

    public bool WasSeenInPool(string userId, Guid eventId)
    {
        lock (_gate)
        {
            return _poolSeen.Contains((userId, eventId));
        }
    }

    public Task<EventDto> CreateAsync(string userId, SaveEventDto request, CancellationToken ct)
    {
        if (FailNextCreate)
        {
            FailNextCreate = false;
            throw new WineMatchException(ErrorCodes.ValidationFailed, "invalid");
        }

        var photos = new List<EventPhotoDto>();
        foreach (var photo in request.Photos ?? [])
        {
            photos.Add(new EventPhotoDto(photo.PhotoId, photos.Count, photo.Width, photo.Height));
        }

        var item = new EventDto(
            request.Id,
            userId,
            request.Title ?? string.Empty,
            request.Description,
            request.StartsAt,
            request.EndsAt,
            request.Visibility ?? "Public",
            request.City!,
            request.Place,
            request.Options ?? new EventOptionsDto(false, false, false, false),
            request.SourceUrl,
            photos,
            new EventCountsDto(0, 0, 0, 0, 0),
            null,
            null,
            true,
            true,
            Now);
        lock (_gate)
        {
            _events[item.Id] = item;
        }

        return Task.FromResult(item);
    }

    public Task<EventDto> UpdateAsync(string userId, Guid eventId, SaveEventDto request, CancellationToken ct)
    {
        lock (_gate)
        {
            var item = RequireOwn(userId, eventId) with
            {
                Title = request.Title ?? string.Empty,
                Description = request.Description,
                StartsAt = request.StartsAt,
                EndsAt = request.EndsAt,
                Options = request.Options ?? new EventOptionsDto(false, false, false, false),
            };
            _events[eventId] = item;
            return Task.FromResult(item);
        }
    }

    /// <summary>Test only: rewrites a stored event.</summary>
    public void Change(Guid eventId, Func<EventDto, EventDto> change)
    {
        lock (_gate)
        {
            _events[eventId] = change(_events[eventId]);
        }
    }

    public Task<DeletedEventDto> DeleteAsync(string userId, Guid eventId, CancellationToken ct)
    {
        lock (_gate)
        {
            var item = RequireOwn(userId, eventId);
            _events.Remove(eventId);
            return Task.FromResult(new DeletedEventDto(item.Photos.Select(p => p.PhotoId).ToList()));
        }
    }

    public Task<EventDto> AddPhotoAsync(string userId, Guid eventId, EventPhotoRefDto photo, CancellationToken ct)
    {
        lock (_gate)
        {
            var item = RequireOwn(userId, eventId);
            item = item with { Photos = [.. item.Photos, new EventPhotoDto(photo.PhotoId, item.Photos.Count, photo.Width, photo.Height)] };
            _events[eventId] = item;
            return Task.FromResult(item);
        }
    }

    public Task<EventDto> DeletePhotoAsync(string userId, Guid eventId, Guid photoId, CancellationToken ct)
    {
        lock (_gate)
        {
            var item = RequireOwn(userId, eventId);
            item = item with { Photos = item.Photos.Where(p => p.PhotoId != photoId).ToList() };
            _events[eventId] = item;
            return Task.FromResult(item);
        }
    }

    public Task<EventDto> GetAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(ForViewer(RequireVisible(viewerId, eventId), viewerId));
        }
    }

    public Task<EventPageDto> SearchAsync(string viewerId, EventSearchQuery query, CancellationToken ct)
    {
        lock (_gate)
        {
            var items = _events.Values.Where(e => e.Visibility == "Public" && (query.CountryCode is null || e.City.CountryCode == query.CountryCode)).OrderBy(e => e.StartsAt).Select(e => ForViewer(e, viewerId)).ToList();
            return Task.FromResult(new EventPageDto(items, null));
        }
    }

    public Task<EventListPageDto> ListByOrganizerAsync(string organizerId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_gate)
        {
            var items = _events.Values.Where(e => e.OrganizerId == organizerId && CanSee(e, viewerId)).Select(e => ForViewer(e, viewerId)).ToList();
            return Task.FromResult(new EventListPageDto(items, page ?? 1, pageSize ?? 20, items.Count));
        }
    }

    public Task<InviteResultDto> InviteAsync(Guid eventId, string inviterId, InviteDto request, CancellationToken ct)
    {
        lock (_gate)
        {
            var item = RequireVisible(inviterId, eventId);
            if (!CanInvite(item, inviterId))
            {
                throw new WineMatchException(ErrorCodes.EventInviteForbidden, "not allowed", StatusCodes.Status403Forbidden);
            }

            if (_invitations.Any(i => i.EventId == eventId && i.InviteeId == request.InviteeId))
            {
                return Task.FromResult(new InviteResultDto(false));
            }

            _invitations.Add((eventId, request.InviteeId, inviterId, request.Source));
            return Task.FromResult(new InviteResultDto(true));
        }
    }

    public Task<EventDto> AnswerAsync(Guid eventId, string userId, AnswerDto request, CancellationToken ct)
    {
        lock (_gate)
        {
            var item = RequireVisible(userId, eventId);
            if (!item.Options.Answers)
            {
                throw new WineMatchException(ErrorCodes.EventAnswersDisabled, "off", StatusCodes.Status409Conflict);
            }

            _answers.RemoveAll(a => a.EventId == eventId && a.UserId == userId);
            _answers.Add((eventId, userId, request.Answer));
            return Task.FromResult(ForViewer(item, userId));
        }
    }

    public Task<EventDto> ClearAnswerAsync(Guid eventId, string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            _answers.RemoveAll(a => a.EventId == eventId && a.UserId == userId);
            return Task.FromResult(ForViewer(RequireVisible(userId, eventId), userId));
        }
    }

    public Task<EventChatMembersDto> ListChatMembersAsync(Guid eventId, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_events.TryGetValue(eventId, out var item))
            {
                throw new WineMatchException(ErrorCodes.EventNotFound, "No event.", StatusCodes.Status404NotFound);
            }

            var going = _answers.Where(a => a.EventId == eventId && a.Answer == "Going").Select(a => a.UserId).ToList();
            return Task.FromResult(new EventChatMembersDto(item.OrganizerId, item.Title, item.Options.GroupChat && item.Options.Answers, going));
        }
    }

    public Task<GuestListDto> ListGuestsAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        lock (_gate)
        {
            var item = RequireVisible(viewerId, eventId);
            if (item.OrganizerId != viewerId)
            {
                throw new WineMatchException(ErrorCodes.EventGuestsPrivate, "private", StatusCodes.Status403Forbidden);
            }

            var guests = _invitations.Where(i => i.EventId == eventId).Select(i => new GuestDto(i.InviteeId, null, i.InviterId)).ToList();
            return Task.FromResult(new GuestListDto(guests));
        }
    }

    public Task<InvitationPageDto> ListInvitationsAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_gate)
        {
            var items = _invitations
                .Where(i => i.InviteeId == userId && i.Source == "Forward" && _events.ContainsKey(i.EventId))
                .Select(i => new InvitationDto(ForViewer(_events[i.EventId], userId), i.InviterId, i.Source, Now))
                .ToList();
            return Task.FromResult(new InvitationPageDto(items, page ?? 1, pageSize ?? 20, items.Count));
        }
    }

    public Task<IReadOnlyList<EventDto>> ListInvitableAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<EventDto>>(_events.Values.Where(e => CanSee(e, userId) && CanInvite(e, userId)).Select(e => ForViewer(e, userId)).ToList());
        }
    }

    public Task<IReadOnlyList<EventDto>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, int limit, CancellationToken ct)
    {
        lock (_gate)
        {
            var items = _events.Values
                .Where(e => e.Visibility == "Public" && e.OrganizerId != userId && (countryCode is null || e.City.CountryCode == countryCode) && !_poolSeen.Contains((userId, e.Id)))
                .Take(limit)
                .Select(e => ForViewer(e, userId))
                .ToList();
            return Task.FromResult<IReadOnlyList<EventDto>>(items);
        }
    }

    public Task MarkPoolSeenAsync(string userId, MarkPoolEventsSeenDto request, CancellationToken ct)
    {
        lock (_gate)
        {
            foreach (var id in request.EventIds)
            {
                _poolSeen.Add((userId, id));
            }
        }

        return Task.CompletedTask;
    }

    public Task<EventCommentPageDto> ListCommentsAsync(Guid eventId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_gate)
        {
            RequireVisible(viewerId, eventId);
            return Task.FromResult(new EventCommentPageDto([], page ?? 1, pageSize ?? 20, 0));
        }
    }

    public Task<EventCommentDto> GetCommentAsync(Guid eventId, Guid commentId, string viewerId, CancellationToken ct)
    {
        lock (_gate)
        {
            RequireVisible(viewerId, eventId);
            return Task.FromResult(_comments.Find(c => c.Id == commentId && c.EventId == eventId)
                ?? throw new WineMatchException(ErrorCodes.CommentNotFound, "missing", StatusCodes.Status404NotFound));
        }
    }

    public Task<EventCommentDto> AddCommentAsync(Guid eventId, string userId, AddCommentDto request, CancellationToken ct)
    {
        lock (_gate)
        {
            RequireVisible(userId, eventId);
            var comment = new EventCommentDto(request.Id, eventId, userId, request.Text ?? string.Empty, Now);
            _comments.Add(comment);
            return Task.FromResult(comment);
        }
    }

    public Task DeleteCommentAsync(Guid eventId, Guid commentId, string userId, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    private EventDto RequireVisible(string viewerId, Guid eventId)
    {
        if (_events.TryGetValue(eventId, out var item) && CanSee(item, viewerId))
        {
            return item;
        }

        throw new WineMatchException(ErrorCodes.EventNotFound, "missing", StatusCodes.Status404NotFound);
    }

    private EventDto RequireOwn(string userId, Guid eventId)
    {
        if (_events.TryGetValue(eventId, out var item) && item.OrganizerId == userId)
        {
            return item;
        }

        throw new WineMatchException(ErrorCodes.EventNotFound, "missing", StatusCodes.Status404NotFound);
    }

    private bool IsInvited(Guid eventId, string userId)
    {
        return _invitations.Any(i => i.EventId == eventId && i.InviteeId == userId);
    }

    private bool CanSee(EventDto item, string viewerId)
    {
        return item.Visibility == "Public" || item.OrganizerId == viewerId || IsInvited(item.Id, viewerId);
    }

    private bool CanInvite(EventDto item, string userId)
    {
        return item.Visibility == "Public" || item.OrganizerId == userId || (item.Options.GuestsCanInvite && IsInvited(item.Id, userId));
    }

    private EventDto ForViewer(EventDto item, string viewerId)
    {
        var inviter = _invitations.Where(i => i.EventId == item.Id && i.InviteeId == viewerId).Select(i => i.InviterId).FirstOrDefault();
        var answer = _answers.Where(a => a.EventId == item.Id && a.UserId == viewerId).Select(a => a.Answer).FirstOrDefault();
        return item with { ViewerAnswer = answer, ViewerInvitedBy = inviter, ViewerCanInvite = CanInvite(item, viewerId), ViewerCanSeeGuests = item.OrganizerId == viewerId };
    }

    public List<string> DeletedUsers { get; } = [];

    public List<DeletedEventPhotoDto> DeletedPhotos { get; } = [];

    /// <summary>What the service would export; by default an object naming the user.</summary>
    public JsonElement? Export { get; set; }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(Export ?? JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["userId"] = userId }));
    }

    public Task<EventsUserDataDto> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        DeletedUsers.Add(userId);
        return Task.FromResult(new EventsUserDataDto([.. DeletedPhotos]));
    }
}
