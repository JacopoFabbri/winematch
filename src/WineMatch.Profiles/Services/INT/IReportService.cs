using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Services.INT;

public interface IReportService
{
    Task<Report> OpenAsync(CreateReportRequest request, CancellationToken ct);

    Task<Report> GetAsync(Guid id, CancellationToken ct);

    Task<ReportPage> ListAsync(ReportStatus status, int? page, int? pageSize, CancellationToken ct);

    Task<Report> ReviewAsync(Guid id, ReviewReportRequest request, CancellationToken ct);
}
