namespace WineMatch.Profiles.Models;

/// <summary>A user's report of some content or of another user, waiting for (or after) an admin's review.</summary>
public sealed record Report
{
    public const int IdMaxLength = 64;
    public const int NoteMaxLength = 1000;
    public const int ExcerptMaxLength = 2000;
    public const int EvidenceMaxLength = 20000;

    public required Guid Id { get; init; }

    public required string ReporterId { get; init; }

    public required ReportTarget TargetType { get; init; }

    public required string TargetId { get; init; }

    public string? ParentId { get; init; }

    public required string OwnerId { get; init; }

    public required ReportReason Reason { get; init; }

    public string? Note { get; init; }

    public string? Excerpt { get; init; }

    public string? Evidence { get; init; }

    public required ReportStatus Status { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ReviewedAt { get; init; }

    public string? ReviewedBy { get; init; }

    public static Report Open(ReportDraft draft, DateTimeOffset now)
    {
        return new()
        {
            Id = draft.Id,
            ReporterId = draft.ReporterId,
            TargetType = draft.TargetType,
            TargetId = draft.TargetId,
            ParentId = draft.ParentId,
            OwnerId = draft.OwnerId,
            Reason = draft.Reason,
            Note = draft.Note,
            Excerpt = draft.Excerpt,
            Evidence = draft.Evidence,
            Status = ReportStatus.Open,
            CreatedAt = now,
        };
    }
}
