namespace WineMatch.Notifications.Models;

public static class NotificationLimits
{
    public const int UserIdMaxLength = 64;
    public const int GroupKeyMaxLength = 256;
    public const int ContentTypeMaxLength = 32;
    public const int LanguageLength = 2;
    public const int EmailMaxLength = 254;
    public const int EndpointMaxLength = 2048;
    public const int MaxSubscriptionsPerUser = 20;
    public const int MaxReadIds = 100;
    public const string DefaultLanguage = "it";

    /// <summary>The languages of the site (and of the email templates).</summary>
    public static readonly string[] Languages = ["it", "en", "fr", "de", "es"];
}
