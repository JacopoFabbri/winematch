using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Controllers;

/// <summary>Read receipts and "is typing" of the caller, for all their chats.</summary>
[ApiController]
[Route("api/v1/chat/preferences")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class ChatPreferencesController : V1ControllerBase
{
    private readonly IChatClient _chat;
    private readonly IChatV1Mapper _mapper;

    public ChatPreferencesController(IChatClient chat, IChatV1Mapper mapper)
    {
        _chat = chat;
        _mapper = mapper;
    }

    [HttpGet]
    public async Task<ChatPreferencesResult> Get(CancellationToken ct)
    {
        return _mapper.ToPreferences(await _chat.GetPreferencesAsync(CurrentUserId, ct));
    }

    [HttpPut]
    public async Task<ChatPreferencesResult> Save(SaveChatPreferencesV1Request request, CancellationToken ct)
    {
        return _mapper.ToPreferences(await _chat.SavePreferencesAsync(CurrentUserId, _mapper.ToSavePreferences(request), ct));
    }
}
