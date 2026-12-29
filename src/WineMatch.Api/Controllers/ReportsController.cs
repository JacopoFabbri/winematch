using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>Reports of users and content; the admins review them in <see cref="AdminReportsController"/>.</summary>
[ApiController]
[Route("api/v1/reports")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class ReportsController : V1ControllerBase
{
    private readonly IModerationService _moderation;

    public ReportsController(IModerationService moderation)
    {
        _moderation = moderation;
    }

    [HttpPost]
    public Task<ReportCreatedResult> Report(CreateReportV1Request request, CancellationToken ct)
    {
        return _moderation.ReportAsync(CurrentUserId, request, ct);
    }
}
