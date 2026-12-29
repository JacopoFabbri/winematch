using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.Services.IMPL;

public sealed class ReportService : IReportService
{
    private readonly IReportSubService _reports;
    private readonly TimeProvider _time;

    public ReportService(IReportSubService reports, TimeProvider time)
    {
        _reports = reports;
        _time = time;
    }

    public Task<Report> OpenAsync(CreateReportRequest request, CancellationToken ct)
    {
        return _reports.OpenAsync(request, _time.GetUtcNow(), ct);
    }

    public Task<Report> GetAsync(Guid id, CancellationToken ct)
    {
        return _reports.GetAsync(id, ct);
    }

    public Task<ReportPage> ListAsync(ReportStatus status, int? page, int? pageSize, CancellationToken ct)
    {
        return _reports.ListAsync(status, PageRequest.Create(page, pageSize), ct);
    }

    public Task<Report> ReviewAsync(Guid id, ReviewReportRequest request, CancellationToken ct)
    {
        return _reports.ReviewAsync(id, request, _time.GetUtcNow(), ct);
    }
}
