namespace WineMatch.Api.Services.INT;

/// <summary>The violations of the site's Content-Security-Policy that browsers report: written to the log.</summary>
public interface ICspReportService
{
    Task RecordAsync(Stream body, CancellationToken ct);
}
