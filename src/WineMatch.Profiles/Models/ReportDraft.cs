namespace WineMatch.Profiles.Models;

/// <summary>A report request after validation: the required fields are there and the texts are trimmed.</summary>
public sealed record ReportDraft(
    Guid Id,
    string ReporterId,
    ReportTarget TargetType,
    string TargetId,
    string? ParentId,
    string OwnerId,
    ReportReason Reason,
    string? Note,
    string? Excerpt,
    string? Evidence);
