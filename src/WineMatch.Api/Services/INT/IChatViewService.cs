using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>The chats of the caller with the participants' names (Chat + Profiles).</summary>
public interface IChatViewService
{
    Task<ChatPageResult> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    Task<ChatDetailResult> StartAsync(string userId, StartChatV1Request request, CancellationToken ct);

    Task<ChatDetailResult> GetAsync(string userId, Guid chatId, CancellationToken ct);

    Task<SentChatMessageResult> SendAsync(string userId, Guid chatId, SendChatMessageV1Request request, CancellationToken ct);
}
