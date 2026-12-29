using Microsoft.AspNetCore.Mvc;
using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;

namespace WineMatch.Events.Controllers;

/// <summary>Invitations, answers, guest lists and the events of the pool.</summary>
[ApiController]
[Route("internal/events")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalEventGuestsController : ControllerBase
{
    private readonly IEventGuestService _guests;

    public InternalEventGuestsController(IEventGuestService guests)
    {
        _guests = guests;
    }

    [HttpPost("events/{eventId:guid}/invitations")]
    public Task<InviteResult> Invite(Guid eventId, [FromQuery] string userId, InviteRequest request, CancellationToken ct)
    {
        return _guests.InviteAsync(eventId, userId, request, ct);
    }

    [HttpPut("events/{eventId:guid}/answers/{userId}")]
    public Task<EventView> Answer(Guid eventId, string userId, AnswerRequest request, CancellationToken ct)
    {
        return _guests.AnswerAsync(eventId, userId, request, ct);
    }

    [HttpDelete("events/{eventId:guid}/answers/{userId}")]
    public Task<EventView> ClearAnswer(Guid eventId, string userId, CancellationToken ct)
    {
        return _guests.ClearAnswerAsync(eventId, userId, ct);
    }

    [HttpGet("events/{eventId:guid}/guests")]
    public Task<GuestList> Guests(Guid eventId, [FromQuery] string viewerId, CancellationToken ct)
    {
        return _guests.ListGuestsAsync(eventId, viewerId, ct);
    }

    /// <summary>For the gateway, which keeps the group chat of the event with these people.</summary>
    [HttpGet("events/{eventId:guid}/chat-members")]
    public Task<EventChatMembers> ChatMembers(Guid eventId, CancellationToken ct)
    {
        return _guests.ListChatMembersAsync(eventId, ct);
    }

    [HttpGet("users/{userId}/invitations")]
    public Task<InvitationPage> Received(string userId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _guests.ListReceivedAsync(userId, page, pageSize, ct);
    }

    [HttpGet("users/{userId}/invitable")]
    public Task<IReadOnlyList<EventView>> Invitable(string userId, CancellationToken ct)
    {
        return _guests.ListInvitableAsync(userId, ct);
    }

    [HttpGet("users/{userId}/pool")]
    public Task<IReadOnlyList<EventView>> Pool(string userId, [FromQuery] string? countryCode, [FromQuery] string? cityOsmId, [FromQuery] int? limit, CancellationToken ct)
    {
        return _guests.ListForPoolAsync(userId, countryCode, cityOsmId, limit, ct);
    }

    [HttpPost("users/{userId}/pool/seen")]
    public async Task<IActionResult> PoolSeen(string userId, MarkPoolSeenRequest request, CancellationToken ct)
    {
        await _guests.MarkPoolSeenAsync(userId, request, ct);
        return NoContent();
    }
}
