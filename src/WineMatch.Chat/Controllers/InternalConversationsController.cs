using Microsoft.AspNetCore.Mvc;
using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;

namespace WineMatch.Chat.Controllers;

/// <summary>Chats of a user: the server stores and orders MLS messages it cannot read. Called by the gateway only.</summary>
[ApiController]
[Route("internal/chat/users/{userId}/conversations")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalConversationsController : ControllerBase
{
    private readonly IConversationService _conversations;

    public InternalConversationsController(IConversationService conversations)
    {
        _conversations = conversations;
    }

    [HttpPost]
    public Task<ConversationDetail> Start(string userId, StartConversationRequest request, CancellationToken ct)
    {
        return _conversations.StartAsync(userId, request, ct);
    }

    [HttpPost("event-invites")]
    public Task<ConversationDetail> SendEventInvite(string userId, SendEventInviteRequest request, CancellationToken ct)
    {
        return _conversations.SendEventInviteAsync(userId, request, ct);
    }

    [HttpGet]
    public Task<ConversationPage> List(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _conversations.ListAsync(userId, page, pageSize, ct);
    }

    [HttpGet("{conversationId:guid}")]
    public Task<ConversationDetail> Get(string userId, Guid conversationId, CancellationToken ct)
    {
        return _conversations.GetAsync(userId, conversationId, ct);
    }

    [HttpPost("{conversationId:guid}/key-packages/claim")]
    public Task<IReadOnlyList<ClaimedKeyPackage>> ClaimKeyPackages(string userId, Guid conversationId, ClaimKeyPackagesRequest request, CancellationToken ct)
    {
        return _conversations.ClaimKeyPackagesAsync(userId, conversationId, request, ct);
    }

    [HttpPost("{conversationId:guid}/messages")]
    public Task<SentMessage> Send(string userId, Guid conversationId, SendMessageRequest request, CancellationToken ct)
    {
        return _conversations.SendAsync(userId, conversationId, request, ct);
    }

    [HttpGet("{conversationId:guid}/messages")]
    public Task<MessageList> ListMessages(string userId, Guid conversationId, long? afterSeq, int? limit, CancellationToken ct)
    {
        return _conversations.ListMessagesAsync(userId, conversationId, afterSeq, limit, ct);
    }

    [HttpPost("{conversationId:guid}/read")]
    public async Task<NoContentResult> MarkRead(string userId, Guid conversationId, CancellationToken ct)
    {
        await _conversations.MarkReadAsync(userId, conversationId, ct);
        return NoContent();
    }

    [HttpPost("{conversationId:guid}/typing")]
    public async Task<NoContentResult> Typing(string userId, Guid conversationId, CancellationToken ct)
    {
        await _conversations.TypingAsync(userId, conversationId, ct);
        return NoContent();
    }

    [HttpPost("{conversationId:guid}/files")]
    public Task<FileView> RegisterFile(string userId, Guid conversationId, RegisterFileRequest request, CancellationToken ct)
    {
        return _conversations.RegisterFileAsync(userId, conversationId, request, ct);
    }

    [HttpGet("{conversationId:guid}/files/{fileId:guid}")]
    public Task<FileView> GetFile(string userId, Guid conversationId, Guid fileId, CancellationToken ct)
    {
        return _conversations.GetFileAsync(userId, conversationId, fileId, ct);
    }
}
