using System.ComponentModel.DataAnnotations;

namespace WineMatch.Notifications.Options;

/// <summary>SMTP server of the notification emails (Mailpit in development, Brevo in production). No host: no emails.</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string? Host { get; set; }

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    public string? UserName { get; set; }

    /// <summary>Secret: from the deploy secrets, never in appsettings.</summary>
    public string? Password { get; set; }

    /// <summary>STARTTLS; off only for the development fake server.</summary>
    public bool EnableSsl { get; set; } = true;

    [Required]
    [EmailAddress]
    public string FromAddress { get; set; } = "no-reply@pacoaccess.com";

    [Required]
    public string FromName { get; set; } = "WineMatch";
}
