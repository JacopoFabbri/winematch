using System.Security.Claims;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

public interface ISessionService
{
    /// <summary>The caller's session; anonymous callers get <c>Authenticated = false</c>.</summary>
    Task<CurrentUserResult> GetAsync(ClaimsPrincipal user, CancellationToken ct);
}
