using System.Security.Claims;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Services.IMPL;

public sealed class SessionService : ISessionService
{
    private readonly ISuspensionSubService _suspensions;
    private readonly IV1Mapper _mapper;

    public SessionService(ISuspensionSubService suspensions, IV1Mapper mapper)
    {
        _suspensions = suspensions;
        _mapper = mapper;
    }

    public async Task<CurrentUserResult> GetAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var suspended = user.FindFirstValue(WineMatchClaims.Subject) is { } userId && await _suspensions.IsSuspendedAsync(userId, ct);
        return _mapper.ToCurrentUser(user, suspended);
    }
}
