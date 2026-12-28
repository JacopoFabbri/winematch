using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Clients.IMPL;

/// <summary>
/// A failure is logged by the caller and the notification stays in the app. The endpoint is the push service URL the browser gave (Google, Mozilla, Apple).
/// </summary>
public sealed class WebPushClient : IWebPushClient
{
    private readonly HttpClient _http;

    public WebPushClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<PushDelivery> SendAsync(PushSubscription subscription, WebPushMessage message, string authorization, TimeSpan timeToLive, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, subscription.Endpoint);
        request.Headers.TryAddWithoutValidation("Authorization", authorization);
        request.Headers.Add("TTL", ((long)timeToLive.TotalSeconds).ToString(CultureInfo.InvariantCulture));
        request.Headers.Add("Urgency", "normal");
        request.Content = new ByteArrayContent(message.Body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Content.Headers.ContentEncoding.Add("aes128gcm");

        using var response = await _http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
        {
            return PushDelivery.Delivered;
        }

        return response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone ? PushDelivery.Gone : PushDelivery.Failed;
    }
}
