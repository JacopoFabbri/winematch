using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Server-Sent Events for the open pages: new messages, read receipts, "is typing", chat list changes and
/// notifications. The browser's <c>EventSource</c> reconnects by itself and sends the session cookie.
/// </summary>
[ApiController]
[Route("api/v1/events")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class LiveEventsController : V1ControllerBase
{
    private readonly ILiveEventService _live;

    public LiveEventsController(ILiveEventService live)
    {
        _live = live;
    }

    [HttpGet]
    public IResult Stream(CancellationToken ct)
    {
        // Subscribed before the response starts, so "too many pages" is still a 429 ProblemDetails.
        var subscription = _live.Open(CurrentUserId);
        return TypedResults.ServerSentEvents(_live.StreamAsync(subscription, ct));
    }
}
