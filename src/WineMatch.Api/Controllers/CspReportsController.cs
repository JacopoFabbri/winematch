using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Where browsers send the violations of the site's Content-Security-Policy (deploy/Caddyfile, report-uri). Open to
/// anyone, without the X-CSRF header (see <see cref="Security.CsrfHeaderMiddleware"/>): the browser sends the report on
/// its own, and the endpoint only writes a log line.
/// </summary>
[ApiController]
[Route("api/v1/csp-reports")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.CspReport)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class CspReportsController : ControllerBase
{
    private readonly ICspReportService _reports;

    public CspReportsController(ICspReportService reports)
    {
        _reports = reports;
    }

    [HttpPost]
    public async Task<NoContentResult> Post(CancellationToken ct)
    {
        await _reports.RecordAsync(Request.Body, ct);
        return NoContent();
    }
}
