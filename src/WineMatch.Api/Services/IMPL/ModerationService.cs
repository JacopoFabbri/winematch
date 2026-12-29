using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Services.IMPL;

public sealed partial class ModerationService : IModerationService
{
    private const string OpenStatus = "Open";
    private const string Dismiss = "Dismiss";
    private const string Remove = "Remove";
    private const string Resolve = "Resolve";
    private const string ActionTaken = "ActionTaken";

    private static readonly HashSet<string> TargetTypes = new(StringComparer.Ordinal) { "Profile", "ProfilePhoto", "Post", "PostComment", "Event", "EventComment", "Chat" };
    private static readonly HashSet<string> Reasons = new(StringComparer.Ordinal) { "Spam", "Harassment", "Inappropriate", "Underage", "FakeProfile", "Other" };
    private static readonly HashSet<string> Statuses = new(StringComparer.Ordinal) { OpenStatus, "Dismissed", ActionTaken };

    private readonly IProfilesClient _profiles;
    private readonly ISocialClient _social;
    private readonly IEventsClient _events;
    private readonly IPhotoSubService _photos;
    private readonly IDisplayNameSubService _names;
    private readonly IReportedContentSubService _content;
    private readonly IModerationEventsSubService _messages;
    private readonly ISuspensionSubService _suspensions;
    private readonly IIdentityAdminClient _identity;
    private readonly IModerationV1Mapper _mapper;
    private readonly TimeProvider _time;
    private readonly ILogger<ModerationService> _logger;

    public ModerationService(
        IProfilesClient profiles,
        ISocialClient social,
        IEventsClient events,
        IPhotoSubService photos,
        IDisplayNameSubService names,
        IReportedContentSubService content,
        IModerationEventsSubService messages,
        ISuspensionSubService suspensions,
        IIdentityAdminClient identity,
        IModerationV1Mapper mapper,
        TimeProvider time,
        ILogger<ModerationService> logger)
    {
        _profiles = profiles;
        _social = social;
        _events = events;
        _photos = photos;
        _names = names;
        _content = content;
        _messages = messages;
        _suspensions = suspensions;
        _identity = identity;
        _mapper = mapper;
        _time = time;
        _logger = logger;
    }

    public async Task<ReportCreatedResult> ReportAsync(string userId, CreateReportV1Request request, CancellationToken ct)
    {
        var problems = new List<FieldProblem>();
        if (request.TargetType is null || !TargetTypes.Contains(request.TargetType))
        {
            problems.Add(FieldProblem.Create("targetType", FieldErrorCodes.Required));
        }

        if (request.Reason is null || !Reasons.Contains(request.Reason))
        {
            problems.Add(FieldProblem.Create("reason", FieldErrorCodes.Required));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The report has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        var content = await _content.ReadAsync(userId, request.TargetType!, request.TargetId, request.ParentId, ct);
        var report = await _profiles.OpenReportAsync(_mapper.ToCreate(Guid.NewGuid(), userId, request, content), ct);
        return new ReportCreatedResult(report.Id, report.Status);
    }

    public async Task<ReportPageResult> ListAsync(string? status, int? page, int? pageSize, CancellationToken ct)
    {
        var wanted = status is not null && Statuses.Contains(status) ? status : OpenStatus;
        var reports = await _profiles.ListReportsAsync(wanted, page, pageSize, ct);
        var users = UsersOf(reports.Items);
        var names = await _names.GetAsync(users, ct);
        var suspended = await _suspensions.LookupAsync(users, ct);
        var items = new List<ReportResult>(reports.Items.Count);
        foreach (var report in reports.Items)
        {
            items.Add(_mapper.ToReport(report, names, suspended));
        }

        return new ReportPageResult(items, reports.Page, reports.PageSize, reports.Total);
    }

    public async Task<ReportResult> ReviewAsync(string adminId, Guid reportId, ReviewReportV1Request request, CancellationToken ct)
    {
        if (request.Decision is not (Dismiss or Remove or Resolve))
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The decision is not valid.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("decision", FieldErrorCodes.InvalidFormat) } });
        }

        var report = await _profiles.GetReportAsync(reportId, ct);
        if (request.Decision == Remove && await RemoveAsync(report, ct))
        {
            // Before closing the report: if that fails, the retry finds the content gone and does not notify twice.
            await _messages.ContentRemovedAsync(report, _time.GetUtcNow(), ct);
        }

        var reviewed = await _profiles.ReviewReportAsync(reportId, new ReviewReportDto(request.Decision == Dismiss ? Dismiss : ActionTaken, adminId), ct);
        var users = UsersOf([reviewed]);
        return _mapper.ToReport(reviewed, await _names.GetAsync(users, ct), await _suspensions.LookupAsync(users, ct));
    }

    public async Task SuspendAsync(string adminId, string userId, CancellationToken ct)
    {
        await _identity.EnsureAvailableAsync(ct);
        // The record first: it closes the account at once, also for the sessions whose cookie still has the role.
        await _suspensions.SuspendAsync(adminId, userId, ct);
        await _identity.RemoveRealmRoleAsync(userId, WineMatchRoles.User, ct);
        LogSuspended(userId, adminId);
    }

    public async Task ReactivateAsync(string adminId, string userId, CancellationToken ct)
    {
        await _identity.EnsureAvailableAsync(ct);
        if (await HasDeclaredAgeAsync(userId, ct))
        {
            await _identity.AddRealmRoleAsync(userId, WineMatchRoles.User, ct);
        }

        await _suspensions.ReactivateAsync(userId, ct);
        LogReactivated(userId, adminId);
    }

    /// <summary>Without the 18+ declaration the role stays out: the user declares at the next visit.</summary>
    private async Task<bool> HasDeclaredAgeAsync(string userId, CancellationToken ct)
    {
        try
        {
            await _profiles.GetAgeDeclarationAsync(userId, ct);
            return true;
        }
        catch (WineMatchException error) when (error.Code == ErrorCodes.AgeDeclarationNotFound)
        {
            return false;
        }
    }

    /// <summary>
    /// Deletes the content as its owner would (same calls and file cleanup), so the owning services need no admin
    /// path. False when there was nothing left to delete (content already gone counts as removed, but nobody is told).
    /// </summary>
    private async Task<bool> RemoveAsync(ReportDto report, CancellationToken ct)
    {
        if (report.Status != OpenStatus)
        {
            return false;
        }

        try
        {
            switch (report.TargetType)
            {
                case "Post" when Guid.TryParse(report.TargetId, out var postId):
                    await _social.DeletePostAsync(report.OwnerId, postId, ct);
                    await _photos.DeleteAsync([PhotoLimits.PostKey(postId)], ct);
                    break;
                case "PostComment" when Guid.TryParse(report.ParentId, out var postId) && Guid.TryParse(report.TargetId, out var commentId):
                    await _social.DeleteCommentAsync(postId, commentId, report.OwnerId, ct);
                    break;
                case "ProfilePhoto" when Guid.TryParse(report.TargetId, out var photoId):
                    await _profiles.DeletePhotoAsync(report.OwnerId, photoId, ct);
                    await _photos.DeleteAsync([PhotoLimits.ProfileKey(photoId, PhotoLimits.Full), PhotoLimits.ProfileKey(photoId, PhotoLimits.Thumb)], ct);
                    break;
                case "Event" when Guid.TryParse(report.TargetId, out var eventId):
                    var deleted = await _events.DeleteAsync(report.OwnerId, eventId, ct);
                    await _photos.DeleteAsync(EventKeys(eventId, deleted.PhotoIds), ct);
                    break;
                case "EventComment" when Guid.TryParse(report.ParentId, out var eventId) && Guid.TryParse(report.TargetId, out var commentId):
                    await _events.DeleteCommentAsync(eventId, commentId, report.OwnerId, ct);
                    break;
                default:
                    throw new WineMatchException(ErrorCodes.ReportRemovalUnsupported, $"Report {report.Id} ({report.TargetType}) has no content to remove.", StatusCodes.Status409Conflict);
            }

            return true;
        }
        catch (WineMatchException error) when (error.StatusCode == StatusCodes.Status404NotFound)
        {
            // Already gone (deleted by the owner or for another report).
            return false;
        }
    }

    private static List<string> EventKeys(Guid eventId, IReadOnlyList<Guid> photoIds)
    {
        var keys = new List<string>(photoIds.Count);
        foreach (var photoId in photoIds)
        {
            keys.Add(PhotoLimits.EventKey(eventId, photoId));
        }

        return keys;
    }

    private static List<string> UsersOf(IReadOnlyList<ReportDto> reports)
    {
        var users = new List<string>(reports.Count * 2);
        foreach (var report in reports)
        {
            users.Add(report.ReporterId);
            users.Add(report.OwnerId);
        }

        return users;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Account {UserId} suspended by {AdminId}")]
    private partial void LogSuspended(string userId, string adminId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Account {UserId} reactivated by {AdminId}")]
    private partial void LogReactivated(string userId, string adminId);
}
