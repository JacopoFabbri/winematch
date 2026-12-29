using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class ReportSubService : IReportSubService
{
    private readonly IReportRepository _reports;

    public ReportSubService(IReportRepository reports)
    {
        _reports = reports;
    }

    public async Task<Report> OpenAsync(CreateReportRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var draft = Validate(request);
        if (string.Equals(draft.ReporterId, draft.OwnerId, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.ReportSelf, "A user cannot report their own content.");
        }

        if (await _reports.FindAsync(draft.Id, ct) is { } same)
        {
            return same;
        }

        if (await _reports.FindOpenAsync(draft.ReporterId, draft.TargetType, draft.TargetId, ct) is { } open)
        {
            return open;
        }

        var report = Report.Open(draft, now);
        return await _reports.TryAddAsync(report, ct) ? report : await GetAsync(draft.Id, ct);
    }

    public async Task<Report> GetAsync(Guid id, CancellationToken ct)
    {
        return await _reports.FindAsync(id, ct) ?? throw NotFound(id);
    }

    public async Task<ReportPage> ListAsync(ReportStatus status, PageRequest page, CancellationToken ct)
    {
        var (items, total) = await _reports.ListAsync(status, page, ct);
        return new ReportPage(items, page.Page, page.PageSize, total);
    }

    public async Task<Report> ReviewAsync(Guid id, ReviewReportRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var status = request.Decision == ReportDecision.Dismiss ? ReportStatus.Dismissed : ReportStatus.ActionTaken;
        if (!await _reports.ReviewAsync(id, status, request.ReviewerId, now, ct))
        {
            await GetAsync(id, ct);
            throw new WineMatchException(ErrorCodes.ReportAlreadyReviewed, $"Report {id} was already reviewed.", StatusCodes.Status409Conflict);
        }

        return await GetAsync(id, ct);
    }

    private static ReportDraft Validate(CreateReportRequest request)
    {
        var problems = new List<FieldProblem>();
        if (request.TargetType is not { } targetType || !Enum.IsDefined(targetType))
        {
            problems.Add(FieldProblem.Create("targetType", FieldErrorCodes.Required));
        }

        if (request.Reason is not { } reason || !Enum.IsDefined(reason))
        {
            problems.Add(FieldProblem.Create("reason", FieldErrorCodes.Required));
        }

        var targetId = Id(problems, "targetId", request.TargetId, required: true);
        var parentId = Id(problems, "parentId", request.ParentId, required: request.TargetType is ReportTarget.PostComment or ReportTarget.EventComment);
        var ownerId = Id(problems, "ownerId", request.OwnerId, required: true);
        var note = Text(problems, "note", request.Note, Report.NoteMaxLength);
        var excerpt = Text(problems, "excerpt", request.Excerpt, Report.ExcerptMaxLength);
        var evidence = Text(problems, "evidence", request.Evidence, Report.EvidenceMaxLength);
        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The report has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        return new ReportDraft(request.Id, request.ReporterId, request.TargetType!.Value, targetId!, parentId, ownerId!, request.Reason!.Value, note, excerpt, evidence);
    }

    private static string? Id(List<FieldProblem> problems, string key, string? value, bool required)
    {
        var clean = value?.Trim();
        if (string.IsNullOrEmpty(clean))
        {
            if (required)
            {
                problems.Add(FieldProblem.Create(key, FieldErrorCodes.Required));
            }

            return null;
        }

        if (clean.Length > Report.IdMaxLength)
        {
            problems.Add(FieldProblem.Create(key, FieldErrorCodes.TooLong));
        }

        return clean;
    }

    private static string? Text(List<FieldProblem> problems, string key, string? value, int maxLength)
    {
        var clean = value?.Trim();
        if (string.IsNullOrEmpty(clean))
        {
            return null;
        }

        if (clean.Length > maxLength)
        {
            problems.Add(FieldProblem.Create(key, FieldErrorCodes.TooLong));
        }

        return clean;
    }

    private static WineMatchException NotFound(Guid id)
    {
        return new WineMatchException(ErrorCodes.ReportNotFound, $"Report {id} does not exist.", StatusCodes.Status404NotFound);
    }
}
