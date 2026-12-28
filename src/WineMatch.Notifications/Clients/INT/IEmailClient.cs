using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Clients.INT;

public interface IEmailClient
{
    /// <summary>False when no SMTP server is configured.</summary>
    bool IsConfigured { get; }

    Task SendAsync(EmailMessage message, CancellationToken ct);
}
