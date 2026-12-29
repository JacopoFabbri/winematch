using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.Controllers;

/// <summary>Reports of users and content, and the admins' review; called by the gateway.</summary>
[ApiController]
[Route("internal/reports")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public InternalReportsController(IReportService reports)
    {
        _reports = reports;
    }

    /// <summary>Idempotent on the id chosen by the gateway.</summary>
    [HttpPost]
    public Task<Report> Open(CreateReportRequest request, CancellationToken ct)
    {
        return _reports.OpenAsync(request, ct);
    }

    [HttpGet]
    public Task<ReportPage> List([FromQuery] ReportStatus status, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _reports.ListAsync(status, page, pageSize, ct);
    }

    [HttpGet("{id:guid}")]
    public Task<Report> Get(Guid id, CancellationToken ct)
    {
        return _reports.GetAsync(id, ct);
    }

    [HttpPost("{id:guid}/review")]
    public Task<Report> Review(Guid id, ReviewReportRequest request, CancellationToken ct)
    {
        return _reports.ReviewAsync(id, request, ct);
    }
}
