using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Events: create (multipart with the photos), change, search, the organizer's profile list, invitations ("Pool" in a
/// chat, "Forward" to "Invitations received"), answers, guests, comments and the import from a link.
/// </summary>
[ApiController]
[Route("api/v1")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class EventsController : V1ControllerBase
{
    private const long CreateRequestLimit = (EventUploadReaderLimits.MaxPhotos * PhotoLimits.MaxBytes) + (256 * 1024);
    private const long PhotoRequestLimit = PhotoLimits.MaxBytes + (64 * 1024);
    private const string Me = "me";
    private const string ImmutableCache = "private, max-age=31536000, immutable";

    private readonly IEventViewService _events;
    private readonly IEventChatService _eventChats;

    public EventsController(IEventViewService events, IEventChatService eventChats)
    {
        _events = events;
        _eventChats = eventChats;
    }

    [HttpPost("events")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [DisableFormValueModelBinding]
    [RequestSizeLimit(CreateRequestLimit)]
    public Task<EventResult> Create(CancellationToken ct)
    {
        return _events.CreateAsync(CurrentUserId, Request.ContentType, Request.Body, ct);
    }

    /// <summary>
    /// Upcoming public events, soonest first; <paramref name="to"/> is the last day included. Not <c>GET events</c>:
    /// that is the live stream of the site.
    /// </summary>
    [HttpGet("events/search")]
    public Task<EventPageResult> Search(
        [FromQuery] string? countryCode,
        [FromQuery] string? cityOsmId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] DateTimeOffset? afterAt,
        [FromQuery] Guid? afterId,
        [FromQuery] int? limit,
        CancellationToken ct)
    {
        return _events.SearchAsync(CurrentUserId, new EventSearchQuery(countryCode, cityOsmId, from, to, afterAt, afterId, limit), ct);
    }

    [HttpPost("events/import")]
    public Task<ImportedEventResult> Import(ImportEventV1Request request, CancellationToken ct)
    {
        return _events.ImportAsync(request, ct);
    }

    [HttpGet("events/invitations")]
    public Task<InvitationPageResult> Invitations([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _events.ListInvitationsAsync(CurrentUserId, page, pageSize, ct);
    }

    /// <summary>Upcoming events the user may invite someone to (the picker of the pool and of the event page).</summary>
    [HttpGet("events/invitable")]
    public Task<IReadOnlyList<EventResult>> Invitable(CancellationToken ct)
    {
        return _events.ListInvitableAsync(CurrentUserId, ct);
    }

    [HttpGet("profiles/{userId}/events")]
    public Task<EventListPageResult> ListByProfile(string userId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        var owner = string.Equals(userId, Me, StringComparison.Ordinal) ? CurrentUserId : userId;
        return _events.ListByProfileAsync(owner, CurrentUserId, page, pageSize, ct);
    }

    [HttpGet("events/{eventId:guid}")]
    public Task<EventResult> Get(Guid eventId, CancellationToken ct)
    {
        return _events.GetAsync(eventId, CurrentUserId, ct);
    }

    [HttpPut("events/{eventId:guid}")]
    public Task<EventResult> Update(Guid eventId, SaveEventV1Request request, CancellationToken ct)
    {
        return _events.UpdateAsync(CurrentUserId, eventId, request, ct);
    }

    [HttpDelete("events/{eventId:guid}")]
    public async Task<IActionResult> Delete(Guid eventId, CancellationToken ct)
    {
        await _events.DeleteAsync(CurrentUserId, eventId, ct);
        return NoContent();
    }

    /// <summary>The body is the image itself (JPEG, PNG or WebP).</summary>
    [HttpPost("events/{eventId:guid}/photos")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [RequestSizeLimit(PhotoRequestLimit)]
    public Task<EventResult> AddPhoto(Guid eventId, CancellationToken ct)
    {
        return _events.AddPhotoAsync(CurrentUserId, eventId, Request.Body, Request.ContentLength, ct);
    }

    [HttpDelete("events/{eventId:guid}/photos/{photoId:guid}")]
    public Task<EventResult> DeletePhoto(Guid eventId, Guid photoId, CancellationToken ct)
    {
        return _events.DeletePhotoAsync(CurrentUserId, eventId, photoId, ct);
    }

    [HttpGet("events/{eventId:guid}/photos/{photoId:guid}")]
    public async Task<IActionResult> GetPhoto(Guid eventId, Guid photoId, CancellationToken ct)
    {
        var file = await _events.OpenPhotoAsync(CurrentUserId, eventId, photoId, ct);
        Response.Headers.CacheControl = ImmutableCache;
        return File(file.Content, file.ContentType);
    }

    [HttpPost("events/{eventId:guid}/invitations")]
    public Task<InviteV1Result> Invite(Guid eventId, InviteV1Request request, CancellationToken ct)
    {
        return _events.InviteAsync(eventId, CurrentUserId, request, ct);
    }

    [HttpPut("events/{eventId:guid}/answer")]
    public Task<EventResult> Answer(Guid eventId, AnswerV1Request request, CancellationToken ct)
    {
        return _events.AnswerAsync(eventId, CurrentUserId, request, ct);
    }

    [HttpDelete("events/{eventId:guid}/answer")]
    public Task<EventResult> ClearAnswer(Guid eventId, CancellationToken ct)
    {
        return _events.ClearAnswerAsync(eventId, CurrentUserId, ct);
    }

    [HttpGet("events/{eventId:guid}/guests")]
    public Task<GuestListResult> Guests(Guid eventId, CancellationToken ct)
    {
        return _events.ListGuestsAsync(eventId, CurrentUserId, ct);
    }

    /// <summary>The group chat of the event, as the caller may see it.</summary>
    [HttpGet("events/{eventId:guid}/chat")]
    public Task<EventChatResult> GetChat(Guid eventId, CancellationToken ct)
    {
        return _eventChats.GetAsync(eventId, CurrentUserId, ct);
    }

    /// <summary>The organizer opens the group chat; the one already open is returned as it is.</summary>
    [HttpPost("events/{eventId:guid}/chat")]
    public Task<EventChatResult> OpenChat(Guid eventId, CancellationToken ct)
    {
        return _eventChats.OpenAsync(eventId, CurrentUserId, ct);
    }

    [HttpGet("events/{eventId:guid}/comments")]
    public Task<CommentPageResult> ListComments(Guid eventId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _events.ListCommentsAsync(eventId, CurrentUserId, page, pageSize, ct);
    }

    [HttpPost("events/{eventId:guid}/comments")]
    public Task<CommentResult> AddComment(Guid eventId, AddCommentV1Request request, CancellationToken ct)
    {
        return _events.AddCommentAsync(eventId, CurrentUserId, request, ct);
    }

    [HttpDelete("events/{eventId:guid}/comments/{commentId:guid}")]
    public async Task<IActionResult> DeleteComment(Guid eventId, Guid commentId, CancellationToken ct)
    {
        await _events.DeleteCommentAsync(eventId, commentId, CurrentUserId, ct);
        return NoContent();
    }
}
