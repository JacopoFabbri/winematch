namespace WineMatch.Api.Models.V1;

/// <summary>
/// A report. <see cref="TargetType"/>: Profile, ProfilePhoto, Post, PostComment, Event, EventComment or Chat;
/// <see cref="TargetId"/> is the id of that content (the user id for a profile, the chat id for a chat);
/// <see cref="ParentId"/> the post or event of a comment; <see cref="OwnerId"/> who wrote or posted it (for a chat,
/// the other user). <see cref="Reason"/>: Spam, Harassment, Inappropriate, Underage, FakeProfile or Other.
/// <see cref="Excerpt"/> is the text as the reporter saw it, <see cref="Evidence"/> the decrypted messages of a chat.
/// </summary>
public sealed record CreateReportV1Request(
    string? TargetType,
    string? TargetId,
    string? ParentId,
    string? OwnerId,
    string? Reason,
    string? Note,
    string? Excerpt,
    string? Evidence);
