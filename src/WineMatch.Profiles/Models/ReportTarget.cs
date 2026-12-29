namespace WineMatch.Profiles.Models;

/// <summary>What a report is about. The id is the target's own (a user id for a profile and for a chat, the other user).</summary>
public enum ReportTarget
{
    Profile,
    ProfilePhoto,
    Post,
    PostComment,
    Event,
    EventComment,
    Chat,
}
