using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Social;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Storage;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed class EventViewService : IEventViewService
{
    private const string ViaPool = "Pool";
    private const string ViaForward = "Forward";

    private readonly IEventsClient _events;
    private readonly IProfilesClient _profiles;
    private readonly IChatClient _chat;
    private readonly IEventUploadReaderSubService _uploads;
    private readonly IEventImportSubService _import;
    private readonly IPhotoSubService _photos;
    private readonly IPhotoAccessSubService _access;
    private readonly IDisplayNameSubService _names;
    private readonly IBlockCheckSubService _blocks;
    private readonly IEventChatSubService _eventChats;
    private readonly IEventsV1Mapper _mapper;
    private readonly TimeProvider _time;

    public EventViewService(
        IEventsClient events,
        IProfilesClient profiles,
        IChatClient chat,
        IEventUploadReaderSubService uploads,
        IEventImportSubService import,
        IPhotoSubService photos,
        IPhotoAccessSubService access,
        IDisplayNameSubService names,
        IBlockCheckSubService blocks,
        IEventChatSubService eventChats,
        IEventsV1Mapper mapper,
        TimeProvider time)
    {
        _events = events;
        _profiles = profiles;
        _chat = chat;
        _uploads = uploads;
        _import = import;
        _photos = photos;
        _access = access;
        _names = names;
        _blocks = blocks;
        _eventChats = eventChats;
        _mapper = mapper;
        _time = time;
    }

    public async Task<EventResult> CreateAsync(string userId, string? contentType, Stream body, CancellationToken ct)
    {
        var upload = await _uploads.ReadAsync(contentType, body, ct);
        var eventId = Guid.CreateVersion7(_time.GetUtcNow());
        var keys = new List<string>();
        var refs = new List<EventPhotoRefDto>(upload.Photos.Count);
        EventDto created;
        try
        {
            foreach (var photo in upload.Photos)
            {
                var photoId = Guid.CreateVersion7(_time.GetUtcNow());
                var stored = await _photos.StoreEventPhotoAsync(eventId, photoId, photo, ct);
                keys.AddRange(stored.Keys);
                refs.Add(new EventPhotoRefDto(photoId, stored.Width, stored.Height));
            }

            created = await _events.CreateAsync(userId, _mapper.ToSave(eventId, upload.Event, refs), ct);
        }
        catch
        {
            await _photos.DeleteAsync(keys, CancellationToken.None);
            throw;
        }

        return await ToResultAsync(created, userId, ct);
    }

    public async Task<EventResult> UpdateAsync(string userId, Guid eventId, SaveEventV1Request request, CancellationToken ct)
    {
        var updated = await _events.UpdateAsync(userId, eventId, _mapper.ToSave(eventId, request, null), ct);
        // The title, the options and the visibility decide the name, the people and the existence of the group chat.
        await _eventChats.TrySyncAsync(eventId, ct);
        return await ToResultAsync(updated, userId, ct);
    }

    public async Task DeleteAsync(string userId, Guid eventId, CancellationToken ct)
    {
        var deleted = await _events.DeleteAsync(userId, eventId, ct);
        var keys = new List<string>(deleted.PhotoIds.Count);
        foreach (var photoId in deleted.PhotoIds)
        {
            keys.Add(PhotoLimits.EventKey(eventId, photoId));
        }

        await _photos.DeleteAsync(keys, ct);
    }

    public async Task<EventResult> AddPhotoAsync(string userId, Guid eventId, Stream body, long? declaredLength, CancellationToken ct)
    {
        // Checked first: no file is written for an event of someone else.
        var current = await _events.GetAsync(eventId, userId, ct);
        if (!string.Equals(current.OrganizerId, userId, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.EventNotFound, $"Event {eventId} is not organized by {userId}.", StatusCodes.Status404NotFound);
        }

        if (current.Photos.Count >= EventUploadReaderLimits.MaxPhotos)
        {
            throw new WineMatchException(ErrorCodes.EventPhotoLimitReached, "The event has the maximum number of photos.", StatusCodes.Status409Conflict);
        }

        var content = await _photos.ReadAsync(body, declaredLength, ct);
        var photoId = Guid.CreateVersion7(_time.GetUtcNow());
        var stored = await _photos.StoreEventPhotoAsync(eventId, photoId, content, ct);
        EventDto updated;
        try
        {
            updated = await _events.AddPhotoAsync(userId, eventId, new EventPhotoRefDto(photoId, stored.Width, stored.Height), ct);
        }
        catch
        {
            await _photos.DeleteAsync(stored.Keys, CancellationToken.None);
            throw;
        }

        return await ToResultAsync(updated, userId, ct);
    }

    public async Task<EventResult> DeletePhotoAsync(string userId, Guid eventId, Guid photoId, CancellationToken ct)
    {
        var updated = await _events.DeletePhotoAsync(userId, eventId, photoId, ct);
        await _photos.DeleteAsync([PhotoLimits.EventKey(eventId, photoId)], ct);
        return await ToResultAsync(updated, userId, ct);
    }

    public async Task<StoredFile> OpenPhotoAsync(string viewerId, Guid eventId, Guid photoId, CancellationToken ct)
    {
        await _access.RequireEventPhotoAsync(viewerId, eventId, photoId, ct);
        return await _photos.OpenAsync(PhotoLimits.EventKey(eventId, photoId), ct)
            ?? throw new WineMatchException(ErrorCodes.EventNotFound, $"No file for photo {photoId} of event {eventId}.", StatusCodes.Status404NotFound);
    }

    public async Task<EventResult> GetAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        return await ToResultAsync(await _events.GetAsync(eventId, viewerId, ct), viewerId, ct);
    }

    public async Task<EventPageResult> SearchAsync(string viewerId, EventSearchQuery query, CancellationToken ct)
    {
        var page = await _events.SearchAsync(viewerId, query, ct);
        var next = page.Next is { } n ? new EventCursorResult(n.At, n.Id) : null;
        return new EventPageResult(await ToResultsAsync(page.Items, viewerId, ct), next);
    }

    public async Task<EventListPageResult> ListByProfileAsync(string ownerId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        var events = await _events.ListByOrganizerAsync(ownerId, viewerId, page, pageSize, ct);
        return new EventListPageResult(await ToResultsAsync(events.Items, viewerId, ct), events.Page, events.PageSize, events.Total);
    }

    public async Task<InvitationPageResult> ListInvitationsAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var invitations = await _events.ListInvitationsAsync(userId, page, pageSize, ct);
        var users = new HashSet<string>(StringComparer.Ordinal);
        foreach (var invitation in invitations.Items)
        {
            users.Add(invitation.InviterId);
            users.Add(invitation.Event.OrganizerId);
        }

        var names = await _names.GetAsync(users, ct);
        var items = new List<InvitationResult>(invitations.Items.Count);
        foreach (var invitation in invitations.Items)
        {
            items.Add(new InvitationResult(_mapper.ToEvent(invitation.Event, names, userId), new PostUserResult(invitation.InviterId, names.GetValueOrDefault(invitation.InviterId), null), invitation.CreatedAt));
        }

        return new InvitationPageResult(items, invitations.Page, invitations.PageSize, invitations.Total);
    }

    public async Task<IReadOnlyList<EventResult>> ListInvitableAsync(string userId, CancellationToken ct)
    {
        return await ToResultsAsync(await _events.ListInvitableAsync(userId, ct), userId, ct);
    }

    public async Task<InviteV1Result> InviteAsync(Guid eventId, string userId, InviteV1Request request, CancellationToken ct)
    {
        var inviteeId = request.UserId?.Trim();
        if (string.IsNullOrEmpty(inviteeId) || request.Via is not (ViaPool or ViaForward))
        {
            var key = string.IsNullOrEmpty(inviteeId) ? "userId" : "via";
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The invitation is not valid.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create(key, FieldErrorCodes.InvalidFormat) } });
        }

        await _profiles.GetAsync(inviteeId, ct);
        await _blocks.EnsureNotBlockedAsync(userId, inviteeId, ct);
        var invited = await _events.InviteAsync(eventId, userId, new InviteDto(inviteeId, request.Via), ct);
        if (request.Via != ViaPool)
        {
            return new InviteV1Result(invited.Created, null);
        }

        var chat = await _chat.SendEventInviteAsync(userId, new SendEventInviteDto(inviteeId, eventId), ct);
        return new InviteV1Result(invited.Created, chat.Conversation.Id);
    }

    public async Task<EventResult> AnswerAsync(Guid eventId, string userId, AnswerV1Request request, CancellationToken ct)
    {
        return await ToResultAsync(await _events.AnswerAsync(eventId, userId, new AnswerDto(request.Answer), ct), userId, ct);
    }

    public async Task<EventResult> ClearAnswerAsync(Guid eventId, string userId, CancellationToken ct)
    {
        return await ToResultAsync(await _events.ClearAnswerAsync(eventId, userId, ct), userId, ct);
    }

    public async Task<GuestListResult> ListGuestsAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        var guests = await _events.ListGuestsAsync(eventId, viewerId, ct);
        var users = new HashSet<string>(StringComparer.Ordinal);
        foreach (var guest in guests.Items)
        {
            users.Add(guest.UserId);
            if (guest.InvitedBy is { } inviter)
            {
                users.Add(inviter);
            }
        }

        var names = await _names.GetAsync(users, ct);
        var items = new List<GuestResult>(guests.Items.Count);
        foreach (var guest in guests.Items)
        {
            items.Add(_mapper.ToGuest(guest, names));
        }

        return new GuestListResult(items);
    }

    public async Task<CommentPageResult> ListCommentsAsync(Guid eventId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        var item = await _events.GetAsync(eventId, viewerId, ct);
        var comments = await _events.ListCommentsAsync(eventId, viewerId, page, pageSize, ct);
        var authors = new List<string>(comments.Items.Count);
        foreach (var comment in comments.Items)
        {
            authors.Add(comment.AuthorId);
        }

        var names = await _names.GetAsync(authors, ct);
        var items = new List<CommentResult>(comments.Items.Count);
        foreach (var comment in comments.Items)
        {
            items.Add(_mapper.ToComment(comment, names, viewerId, item.OrganizerId));
        }

        return new CommentPageResult(items, comments.Page, comments.PageSize, comments.Total);
    }

    public async Task<CommentResult> AddCommentAsync(Guid eventId, string userId, AddCommentV1Request request, CancellationToken ct)
    {
        var comment = await _events.AddCommentAsync(eventId, userId, new AddCommentDto(Guid.CreateVersion7(_time.GetUtcNow()), request.Text), ct);
        var names = await _names.GetAsync([userId], ct);
        // The author of the comment may always delete it.
        return _mapper.ToComment(comment, names, userId, userId);
    }

    public Task DeleteCommentAsync(Guid eventId, Guid commentId, string userId, CancellationToken ct)
    {
        return _events.DeleteCommentAsync(eventId, commentId, userId, ct);
    }

    public Task<ImportedEventResult> ImportAsync(ImportEventV1Request request, CancellationToken ct)
    {
        return _import.ImportAsync(request.Url, ct);
    }

    private async Task<IReadOnlyList<EventResult>> ToResultsAsync(IReadOnlyList<EventDto> items, string viewerId, CancellationToken ct)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var users = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            users.Add(item.OrganizerId);
            if (item.ViewerInvitedBy is { } inviter)
            {
                users.Add(inviter);
            }
        }

        var names = await _names.GetAsync(users, ct);
        var results = new List<EventResult>(items.Count);
        foreach (var item in items)
        {
            results.Add(_mapper.ToEvent(item, names, viewerId));
        }

        return results;
    }

    private async Task<EventResult> ToResultAsync(EventDto item, string viewerId, CancellationToken ct)
    {
        var results = await ToResultsAsync([item], viewerId, ct);
        return results[0];
    }
}
