namespace WineMatch.Notifications.Models;

/// <summary>
/// The data of a push notification: no text, the service worker of the site writes it in the browser's language.
/// It travels encrypted end to end (RFC 8291): the push service cannot read it.
/// </summary>
public sealed record PushPayload(string Type, string? ActorName, string Url)
{
    public static PushPayload Create(NotifyRequest request, string? actorName, string siteUrl)
    {
        return new PushPayload(request.Type.ToString(), actorName, siteUrl.TrimEnd('/') + request.Path);
    }
}
