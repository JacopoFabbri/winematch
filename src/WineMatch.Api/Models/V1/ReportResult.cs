namespace WineMatch.Api.Models.V1;

/// <summary>A report for the admins; the names are null for users without a profile any more.</summary>
public sealed record ReportResult(
    Guid Id,
    string ReporterId,
    string? ReporterName,
    string TargetType,
    string TargetId,
    string? ParentId,
    string OwnerId,
    string? OwnerName,
    string Reason,
    string? Note,
    string? Excerpt,
    string? Evidence,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt,
    bool OwnerSuspended);
