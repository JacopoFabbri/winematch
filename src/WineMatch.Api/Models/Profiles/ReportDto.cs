namespace WineMatch.Api.Models.Profiles;

public sealed record ReportDto(
    Guid Id,
    string ReporterId,
    string TargetType,
    string TargetId,
    string? ParentId,
    string OwnerId,
    string Reason,
    string? Note,
    string? Excerpt,
    string? Evidence,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt,
    string? ReviewedBy);
