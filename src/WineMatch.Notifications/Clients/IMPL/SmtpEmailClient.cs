using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Options;

namespace WineMatch.Notifications.Clients.IMPL;

/// <summary>Plain-text emails over SMTP with STARTTLS (Brevo in production, Mailpit in development).</summary>
public sealed class SmtpEmailClient : IEmailClient
{
    private readonly IOptions<EmailOptions> _options;

    public bool IsConfigured
    {
        get
        {
            return !string.IsNullOrWhiteSpace(_options.Value.Host);
        }
    }

    public SmtpEmailClient(IOptions<EmailOptions> options)
    {
        _options = options;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        var options = _options.Value;
        using var smtp = new SmtpClient(options.Host, options.Port) { EnableSsl = options.EnableSsl };
        if (!string.IsNullOrEmpty(options.UserName))
        {
            smtp.Credentials = new NetworkCredential(options.UserName, options.Password);
        }

        using var mail = new MailMessage(new MailAddress(options.FromAddress, options.FromName), new MailAddress(message.To))
        {
            Subject = message.Subject,
            Body = message.Body,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8,
            IsBodyHtml = false,
        };
        await smtp.SendMailAsync(mail, ct);
    }
}
