namespace WineMatch.Chat.Models;

/// <summary>Sizes of the opaque MLS payloads, checked before they are stored.</summary>
public static class ChatLimits
{
    public const int UserIdMaxLength = 64;
    public const int SignatureKeyMaxBytes = 2048;
    public const int KeyPackageMaxBytes = 16 * 1024;
    public const int MaxKeyPackagesPerUpload = 100;
    public const int MaxClaimDevices = 100;

    /// <summary>A commit carries the update path of the tree: larger than a text message, bounded by the group size.</summary>
    public const int MessageMaxBytes = 256 * 1024;

    public const int WelcomeMaxBytes = 256 * 1024;
    public const int MaxWelcomesPerCommit = 100;
    public const int TitleMaxLength = 200;
    public const int StorageKeyMaxLength = 512;
    public const int DefaultMessageLimit = 100;
    public const int MaxMessageLimit = 500;
}
