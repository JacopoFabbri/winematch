namespace WineMatch.Profiles.Models;

/// <summary>
/// A report from the gateway. <see cref="ParentId"/> is the post or event of a comment; <see cref="Excerpt"/> is
/// the text the reporter saw; <see cref="Evidence"/> the decrypted messages of a chat, which only the reporter's
/// browser can read (end-to-end encryption).
/// </summary>
public sealed record CreateReportRequest(
    Guid Id,
    string ReporterId,
    ReportTarget? TargetType,
    string? TargetId,
    string? ParentId,
    string? OwnerId,
    ReportReason? Reason,
    string? Note,
    string? Excerpt,
    string? Evidence);
