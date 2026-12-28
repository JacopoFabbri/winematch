using Microsoft.Extensions.Options;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Options;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.Discovery.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed class PoolQuerySubService : IPoolQuerySubService
{
    private readonly ICandidateRepository _candidates;
    private readonly IPoolStateRepository _state;
    private readonly IOptions<DiscoveryOptions> _options;

    public PoolQuerySubService(ICandidateRepository candidates, IPoolStateRepository state, IOptions<DiscoveryOptions> options)
    {
        _candidates = candidates;
        _state = state;
        _options = options;
    }

    public Task<List<Candidate>> FindAsync(PoolSettings settings, DateOnly today, CancellationToken ct)
    {
        return _candidates.FindAsync(CandidateFilter.From(settings, today, _options.Value.MaxCandidates), ct);
    }

    public Task MarkSeenAsync(string viewerId, MarkSeenRequest request, DateTimeOffset now, CancellationToken ct)
    {
        if (request.UserIds.Count > MarkSeenRequest.MaxUserIds)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "Too many cards marked as seen at once.",
                extensions: new Dictionary<string, object?>
                {
                    [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("userIds", FieldErrorCodes.TooLong) },
                });
        }

        return _state.MarkSeenAsync(viewerId, request.UserIds, now, ct);
    }
}
