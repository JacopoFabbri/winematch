using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>The admins' queue of reports, oldest first.</summary>
[ApiController]
[Route("api/v1/admin/reports")]
[Authorize(Policy = WineMatchPolicies.Admin)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AdminReportsController : V1ControllerBase
{
    private readonly IModerationService _moderation;

    public AdminReportsController(IModerationService moderation)
    {
        _moderation = moderation;
    }

    [HttpGet]
    public Task<ReportPageResult> List([FromQuery] string? status, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _moderation.ListAsync(status, page, pageSize, ct);
    }

    [HttpPost("{id:guid}/review")]
    public Task<ReportResult> Review(Guid id, ReviewReportV1Request request, CancellationToken ct)
    {
        return _moderation.ReviewAsync(CurrentUserId, id, request, ct);
    }
}
