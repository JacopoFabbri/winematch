using Microsoft.AspNetCore.Mvc;
using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;

namespace WineMatch.Chat.Controllers;

/// <summary>Read receipts and "is typing" of a user, for all their chats.</summary>
[ApiController]
[Route("internal/chat/users/{userId}/preferences")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalChatPreferencesController : ControllerBase
{
    private readonly IChatPreferenceService _preferences;

    public InternalChatPreferencesController(IChatPreferenceService preferences)
    {
        _preferences = preferences;
    }

    [HttpGet]
    public Task<ChatPreferencesView> Get(string userId, CancellationToken ct)
    {
        return _preferences.GetAsync(userId, ct);
    }

    [HttpPut]
    public Task<ChatPreferencesView> Save(string userId, SaveChatPreferencesRequest request, CancellationToken ct)
    {
        return _preferences.SaveAsync(userId, request, ct);
    }
}
