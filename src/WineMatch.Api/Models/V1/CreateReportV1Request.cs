namespace WineMatch.Api.Models.V1;

/// <summary>
/// A report. <see cref="TargetType"/>: Profile, ProfilePhoto, Post, PostComment, Event, EventComment or Chat;
/// <see cref="TargetId"/> is the id of that content (the user id for a profile, the chat id for a chat);
/// <see cref="ParentId"/> the post or event of a comment. <see cref="Reason"/>: Spam, Harassment, Inappropriate,
/// Underage, FakeProfile or Other. Who published it and its text are read by the gateway from the owning service.
/// <see cref="Evidence"/>, only for a chat, is the decrypted messages as the reporter's browser sends them: the server
/// cannot read a chat, so it cannot verify them.
/// </summary>
public sealed record CreateReportV1Request(
    string? TargetType,
    string? TargetId,
    string? ParentId,
    string? Reason,
    string? Note,
    string? Evidence);
