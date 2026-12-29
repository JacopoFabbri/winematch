using System.ComponentModel.DataAnnotations;

namespace WineMatch.Chat.Options;

public sealed class ChatOptions
{
    public const string SectionName = "Chat";

    /// <summary>A chat started from the pool is deleted after this time unless the recipient answers.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "365.00:00:00")]
    public TimeSpan TemporaryLifetime { get; set; } = TimeSpan.FromDays(30);

    /// <summary>Period of the job that deletes the expired temporary chats. Zero disables it.</summary>
    [Range(typeof(TimeSpan), "00:00:00", "1.00:00:00")]
    public TimeSpan ExpiryInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Chat devices (browsers, phones) of one user: each one is a member of every MLS group of the user.</summary>
    [Range(1, 100)]
    public int MaxDevicesPerUser { get; set; } = 20;

    /// <summary>
    /// People in the group chat of an event, organizer included. Every commit carries the keys of the whole group and
    /// every new member a copy of its tree: the size grows with the square of the group.
    /// </summary>
    [Range(2, 200)]
    public int MaxEventParticipants { get; set; } = 50;

    /// <summary>Unused key packages kept for one device.</summary>
    [Range(1, 1000)]
    public int MaxKeyPackagesPerDevice { get; set; } = 100;
}
