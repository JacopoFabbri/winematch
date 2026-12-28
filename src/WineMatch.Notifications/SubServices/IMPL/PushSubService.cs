using System.Text.Json;
using Microsoft.Extensions.Options;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Options;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.Notifications.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Notifications.SubServices.IMPL;

public sealed partial class PushSubService : IPushSubService
{
    /// <summary>The push services accept VAPID tokens up to 24 hours.</summary>
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(12);

    private static readonly JsonSerializerOptions PayloadJson = new(JsonSerializerDefaults.Web);

    private readonly IPushSubscriptionRepository _subscriptions;
    private readonly IVapidKeyRepository _keys;
    private readonly IWebPushClient _push;
    private readonly IOptions<NotificationsOptions> _options;
    private readonly ILogger<PushSubService> _logger;

    public PushSubService(
        IPushSubscriptionRepository subscriptions,
        IVapidKeyRepository keys,
        IWebPushClient push,
        IOptions<NotificationsOptions> options,
        ILogger<PushSubService> logger)
    {
        _subscriptions = subscriptions;
        _keys = keys;
        _push = push;
        _options = options;
        _logger = logger;
    }

    public async Task<PushKeyView> GetPublicKeyAsync(DateTimeOffset now, CancellationToken ct)
    {
        var key = await GetOrCreateKeyAsync(now, ct);
        return new PushKeyView(key.PublicKeyBase64Url);
    }

    public async Task SubscribeAsync(string userId, SubscribeRequest request, DateTimeOffset now, CancellationToken ct)
    {
        List<FieldProblem> problems = [];
        if (!IsPushEndpoint(request.Endpoint))
        {
            problems.Add(FieldProblem.Create("endpoint", FieldErrorCodes.InvalidFormat));
        }

        if (request.P256dh is not { Length: WebPushMessage.PublicKeyLength } key || key[0] != 0x04)
        {
            problems.Add(FieldProblem.Create("p256dh", FieldErrorCodes.InvalidFormat));
        }

        if (request.Auth is not { Length: WebPushMessage.AuthSecretLength })
        {
            problems.Add(FieldProblem.Create("auth", FieldErrorCodes.InvalidFormat));
        }

        if (problems.Count == 0 && await _subscriptions.CountAsync(userId, ct) >= NotificationLimits.MaxSubscriptionsPerUser)
        {
            problems.Add(FieldProblem.Create("endpoint", FieldErrorCodes.OutOfRange));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The push subscription is not valid.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        await _subscriptions.SaveAsync(PushSubscription.Create(userId, request, now), ct);
    }

    public Task UnsubscribeAsync(string userId, UnsubscribeRequest request, CancellationToken ct)
    {
        return string.IsNullOrEmpty(request.Endpoint) ? Task.CompletedTask : _subscriptions.DeleteAsync(userId, request.Endpoint, ct);
    }

    public Task<int> CountAsync(string userId, CancellationToken ct)
    {
        return _subscriptions.CountAsync(userId, ct);
    }

    public async Task<int> SendAsync(NotifyRequest request, string? actorName, DateTimeOffset now, CancellationToken ct)
    {
        var subscriptions = await _subscriptions.ListAsync(request.UserId, ct);
        if (subscriptions.Count == 0)
        {
            return 0;
        }

        var key = await GetOrCreateKeyAsync(now, ct);
        var options = _options.Value;
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(PushPayload.Create(request, actorName, options.SiteUrl), PayloadJson);
        var delivered = 0;
        foreach (var subscription in subscriptions)
        {
            try
            {
                var message = WebPushMessage.Encrypt(plaintext, subscription.P256dh, subscription.Auth);
                var authorization = key.CreateAuthorization(new Uri(subscription.Endpoint), options.PushSubject, now + TokenLifetime);
                var result = await _push.SendAsync(subscription, message, authorization, options.PushTimeToLive, ct);
                if (result == PushDelivery.Delivered)
                {
                    delivered++;
                }
                else if (result == PushDelivery.Gone)
                {
                    await _subscriptions.DeleteAsync(subscription.Id, ct);
                }
                else
                {
                    LogPushRefused(subscription.Id);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogPushFailed(ex, subscription.Id);
            }
        }

        return delivered;
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _subscriptions.DeleteUserAsync(userId, ct);
    }

    internal static bool IsPushEndpoint(string? endpoint)
    {
        return endpoint is { Length: <= NotificationLimits.EndpointMaxLength }
            && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps;
    }

    private async Task<VapidKey> GetOrCreateKeyAsync(DateTimeOffset now, CancellationToken ct)
    {
        return await _keys.GetAsync(ct) ?? await _keys.AddIfMissingAsync(VapidKey.Generate(now), ct);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Push to subscription {SubscriptionId} refused by the push service")]
    private partial void LogPushRefused(Guid subscriptionId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Push to subscription {SubscriptionId} failed")]
    private partial void LogPushFailed(Exception exception, Guid subscriptionId);
}
