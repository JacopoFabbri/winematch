using System.Net.Http.Json;
using WineMatch.Chat.Models;

namespace WineMatch.Chat.Tests;

/// <summary>Calls of one user to the internal API, as the gateway makes them.</summary>
internal sealed class ChatApi
{
    private readonly HttpClient _http;

    public ChatApi(HttpClient http, string userId)
    {
        _http = http;
        UserId = userId;
    }

    public string UserId { get; }

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    private string Base
    {
        get
        {
            return $"internal/chat/users/{UserId}";
        }
    }

    public async Task<DeviceView> RegisterDeviceAsync()
    {
        var response = await _http.PostAsJsonAsync($"{Base}/devices", new RegisterDeviceRequest([1, 2, 3]), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DeviceView>(Json.Options, Ct))!;
    }

    public Task<HttpResponseMessage> UploadKeyPackagesAsync(Guid deviceId, params KeyPackageUpload[] packages)
    {
        return _http.PostAsJsonAsync($"{Base}/devices/{deviceId}/key-packages", new UploadKeyPackagesRequest(packages), Ct);
    }

    public Task<HttpResponseMessage> StartAsync(string otherUserId)
    {
        return _http.PostAsJsonAsync($"{Base}/conversations", new StartConversationRequest(otherUserId), Ct);
    }

    public async Task<ConversationDetail> StartOkAsync(string otherUserId)
    {
        var response = await StartAsync(otherUserId);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ConversationDetail>(Json.Options, Ct))!;
    }

    public Task<HttpResponseMessage> SendAsync(Guid conversationId, SendMessageRequest request)
    {
        return _http.PostAsJsonAsync($"{Base}/conversations/{conversationId}/messages", request, Ct);
    }

    public async Task<SentMessage> SendOkAsync(Guid conversationId, SendMessageRequest request)
    {
        var response = await SendAsync(conversationId, request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SentMessage>(Json.Options, Ct))!;
    }

    public async Task<IReadOnlyList<ClaimedKeyPackage>> ClaimAsync(Guid conversationId, params Guid[] deviceIds)
    {
        var response = await _http.PostAsJsonAsync($"{Base}/conversations/{conversationId}/key-packages/claim", new ClaimKeyPackagesRequest(deviceIds), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<ClaimedKeyPackage>>(Json.Options, Ct))!;
    }

    public Task<MessageList?> MessagesAsync(Guid conversationId, long afterSeq = 0)
    {
        return _http.GetFromJsonAsync<MessageList>($"{Base}/conversations/{conversationId}/messages?afterSeq={afterSeq}", Json.Options, Ct);
    }

    public Task<ConversationPage?> ListAsync()
    {
        return _http.GetFromJsonAsync<ConversationPage>($"{Base}/conversations", Json.Options, Ct);
    }

    public Task<HttpResponseMessage> GetAsync(Guid conversationId)
    {
        return _http.GetAsync($"{Base}/conversations/{conversationId}", Ct);
    }

    public Task<IReadOnlyList<WelcomeView>?> WelcomesAsync(Guid deviceId)
    {
        return _http.GetFromJsonAsync<IReadOnlyList<WelcomeView>>($"{Base}/devices/{deviceId}/welcomes", Json.Options, Ct);
    }

    public Task<HttpResponseMessage> PostAsync(string path)
    {
        return _http.PostAsync($"{Base}/{path}", null, Ct);
    }

    public Task<HttpResponseMessage> SavePreferencesAsync(bool? readReceipts, bool? typingIndicators)
    {
        return _http.PutAsJsonAsync($"{Base}/preferences", new SaveChatPreferencesRequest(readReceipts, typingIndicators), Ct);
    }

    public Task<ChatPreferencesView?> PreferencesAsync()
    {
        return _http.GetFromJsonAsync<ChatPreferencesView>($"{Base}/preferences", Json.Options, Ct);
    }

    public Task<HttpResponseMessage> DeleteAsync(string path)
    {
        return _http.DeleteAsync($"{Base}/{path}", Ct);
    }

    public Task<HttpResponseMessage> PostJsonAsync<T>(string path, T body)
    {
        return _http.PostAsJsonAsync($"{Base}/{path}", body, Ct);
    }
}
