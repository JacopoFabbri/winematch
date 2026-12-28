using Microsoft.Extensions.Options;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Options;
using WineMatch.Notifications.SubServices.INT;

namespace WineMatch.Notifications.SubServices.IMPL;

public sealed partial class EmailSubService : IEmailSubService
{
    private const string SettingsPath = "/notifications/settings";

    private readonly IEmailClient _email;
    private readonly IOptions<NotificationsOptions> _options;
    private readonly ILogger<EmailSubService> _logger;

    public EmailSubService(IEmailClient email, IOptions<NotificationsOptions> options, ILogger<EmailSubService> logger)
    {
        _email = email;
        _options = options;
        _logger = logger;
    }

    public async Task<bool> SendAsync(NotificationSettings settings, NotifyRequest request, string? actorName, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(settings.Email) || !_email.IsConfigured)
        {
            return false;
        }

        var site = _options.Value.SiteUrl.TrimEnd('/');
        var message = EmailTemplate.For(settings.Language, request.Type).Render(settings.Email, actorName, site + request.Path, site + SettingsPath);
        try
        {
            await _email.SendAsync(message, ct);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogEmailFailed(ex, request.Type.ToString());
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification email {NotificationType} failed")]
    private partial void LogEmailFailed(Exception exception, string notificationType);
}
