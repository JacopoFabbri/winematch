using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class SuspensionSubService : ISuspensionSubService
{
    private readonly ISuspensionRepository _suspensions;

    public SuspensionSubService(ISuspensionRepository suspensions)
    {
        _suspensions = suspensions;
    }

    public async Task SuspendAsync(string userId, SuspendRequest request, DateTimeOffset now, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.SuspendedBy))
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The suspension has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("suspendedBy", FieldErrorCodes.Required) } });
        }

        if (string.Equals(userId, request.SuspendedBy, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.SuspendSelf, $"Admin {userId} cannot suspend their own account.");
        }

        await _suspensions.TryAddAsync(Suspension.Create(userId, request.SuspendedBy, now), ct);
    }

    public Task ReactivateAsync(string userId, CancellationToken ct)
    {
        return _suspensions.DeleteUserAsync(userId, ct);
    }

    public async Task<SuspendedUsers> LookupAsync(IReadOnlyList<string>? userIds, CancellationToken ct)
    {
        return new SuspendedUsers(userIds is null or { Count: 0 } ? [] : await _suspensions.ListSuspendedAsync(userIds, ct));
    }
}
