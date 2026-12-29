using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.Services.IMPL;

public sealed partial class CspReportService : ICspReportService
{
    private readonly ICspReportSubService _reports;
    private readonly ILogger<CspReportService> _logger;

    public CspReportService(ICspReportSubService reports, ILogger<CspReportService> logger)
    {
        _reports = reports;
        _logger = logger;
    }

    public async Task RecordAsync(Stream body, CancellationToken ct)
    {
        var violation = await _reports.ReadAsync(body, ct);
        if (violation is not null)
        {
            LogViolation(violation.Directive, violation.Blocked, violation.Page);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "CSP violation: {Directive} blocked {Blocked} on {Page}")]
    private partial void LogViolation(string directive, string blocked, string page);
}
