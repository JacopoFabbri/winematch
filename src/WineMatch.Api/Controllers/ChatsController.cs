using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>
/// The caller's chats. The server relays MLS messages it cannot read: text, photos and receipts are encrypted in
/// the browsers. A first message from the pool opens a temporary chat (30 days), the reply makes it permanent.
/// </summary>
[ApiController]
[Route("api/v1/chats")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class ChatsController : V1ControllerBase
{
    /// <summary>A little over the file limit: the exact limit is checked while reading, with its own code.</summary>
    private const long UploadRequestLimit = ChatFileLimits.MaxBytes + (64 * 1024);

    /// <summary>The files never change (a new file has a new id).</summary>
    private const string ImmutableCache = "private, max-age=31536000, immutable";

    private readonly IChatViewService _chats;
    private readonly IChatFileService _files;
    private readonly IChatClient _chat;
    private readonly IChatV1Mapper _mapper;

    public ChatsController(IChatViewService chats, IChatFileService files, IChatClient chat, IChatV1Mapper mapper)
    {
        _chats = chats;
        _files = files;
        _chat = chat;
        _mapper = mapper;
    }

    [HttpGet]
    public Task<ChatPageResult> List([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _chats.ListAsync(CurrentUserId, page, pageSize, ct);
    }

    /// <summary>The chat with that user: the existing one, or a new temporary one (seen by the other only after the first message).</summary>
    [HttpPost]
    public Task<ChatDetailResult> Start(StartChatV1Request request, CancellationToken ct)
    {
        return _chats.StartAsync(CurrentUserId, request, ct);
    }

    [HttpGet("{chatId:guid}")]
    public Task<ChatDetailResult> Get(Guid chatId, CancellationToken ct)
    {
        return _chats.GetAsync(CurrentUserId, chatId, ct);
    }

    /// <summary>One key package per device, to add those devices to the chat's MLS group.</summary>
    [HttpPost("{chatId:guid}/key-packages/claim")]
    public async Task<IReadOnlyList<ClaimedKeyPackageResult>> ClaimKeyPackages(Guid chatId, ClaimKeyPackagesV1Request request, CancellationToken ct)
    {
        var claimed = await _chat.ClaimKeyPackagesAsync(CurrentUserId, chatId, _mapper.ToClaim(request), ct);
        return claimed.Select(_mapper.ToClaimed).ToList();
    }

    [HttpPost("{chatId:guid}/messages")]
    public Task<SentChatMessageResult> Send(Guid chatId, SendChatMessageV1Request request, CancellationToken ct)
    {
        return _chats.SendAsync(CurrentUserId, chatId, request, ct);
    }

    [HttpGet("{chatId:guid}/messages")]
    public async Task<ChatMessageListResult> ListMessages(Guid chatId, [FromQuery] long? afterSeq, [FromQuery] int? limit, CancellationToken ct)
    {
        return _mapper.ToMessages(await _chat.ListMessagesAsync(CurrentUserId, chatId, afterSeq, limit, ct));
    }

    [HttpPost("{chatId:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid chatId, CancellationToken ct)
    {
        await _chat.MarkReadAsync(CurrentUserId, chatId, ct);
        return NoContent();
    }

    [HttpPost("{chatId:guid}/typing")]
    public async Task<IActionResult> Typing(Guid chatId, CancellationToken ct)
    {
        await _chat.TypingAsync(CurrentUserId, chatId, ct);
        return NoContent();
    }

    /// <summary>An encrypted attachment as the raw body (<c>application/octet-stream</c>); nothing is bound from it.</summary>
    [HttpPost("{chatId:guid}/files")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [RequestSizeLimit(UploadRequestLimit)]
    public Task<ChatFileResult> UploadFile(Guid chatId, CancellationToken ct)
    {
        return _files.UploadAsync(CurrentUserId, chatId, Request.Body, Request.ContentLength, ct);
    }

    [HttpGet("{chatId:guid}/files/{fileId:guid}")]
    public async Task<IActionResult> GetFile(Guid chatId, Guid fileId, CancellationToken ct)
    {
        var file = await _files.OpenAsync(CurrentUserId, chatId, fileId, ct);
        Response.Headers.CacheControl = ImmutableCache;
        return File(file.Content, ChatFileLimits.ContentType);
    }
}
