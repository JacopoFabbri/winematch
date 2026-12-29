using WineMatch.Api.Models.Security;

namespace WineMatch.Api.SubServices.INT;

/// <summary>Reads the violation reports browsers send for the Content-Security-Policy of the site.</summary>
public interface ICspReportSubService
{
    /// <summary>
    /// The violation of a report in the "report-uri" form (<c>{"csp-report": {...}}</c>) or the Reporting API form
    /// (<c>[{"type": "csp-violation", "body": {...}}]</c>); null for a body that is neither, too large or not JSON.
    /// </summary>
    Task<CspViolation?> ReadAsync(Stream body, CancellationToken ct);
}
