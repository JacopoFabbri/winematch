using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.Services.IMPL;

public sealed class SuspensionService : ISuspensionService
{
    private readonly ISuspensionSubService _suspensions;
    private readonly TimeProvider _time;

    public SuspensionService(ISuspensionSubService suspensions, TimeProvider time)
    {
        _suspensions = suspensions;
        _time = time;
    }

    public Task SuspendAsync(string userId, SuspendRequest request, CancellationToken ct)
    {
        return _suspensions.SuspendAsync(userId, request, _time.GetUtcNow(), ct);
    }

    public Task ReactivateAsync(string userId, CancellationToken ct)
    {
        return _suspensions.ReactivateAsync(userId, ct);
    }

    public Task<SuspendedUsers> LookupAsync(SuspensionLookupRequest request, CancellationToken ct)
    {
        return _suspensions.LookupAsync(request.UserIds, ct);
    }
}
