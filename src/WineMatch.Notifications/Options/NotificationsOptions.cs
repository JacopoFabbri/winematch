using System.ComponentModel.DataAnnotations;

namespace WineMatch.Notifications.Options;

public sealed class NotificationsOptions
{
    public const string SectionName = "Notifications";

    /// <summary>Public address of the site: the links of the emails and of the push notifications start here.</summary>
    [Required]
    [Url]
    public string SiteUrl { get; set; } = "http://localhost:4300";

    /// <summary>Contact of the VAPID claims (<c>mailto:</c> or https), read by the push services in case of abuse.</summary>
    [Required]
    public string PushSubject { get; set; } = "mailto:no-reply@pacoaccess.com";

    /// <summary>How long a push service keeps a notification for an offline browser.</summary>
    [Range(typeof(TimeSpan), "00:00:00", "28.00:00:00")]
    public TimeSpan PushTimeToLive { get; set; } = TimeSpan.FromDays(1);
}
