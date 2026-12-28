using Microsoft.AspNetCore.Authorization;

namespace WineMatch.Api.Security;

/// <summary>
/// The caller may use WineMatch: a session with one of <c>WineMatchRoles.Access</c>.
/// Failing it answers 403 <c>ACCOUNT_NO_ACCESS</c>, not <c>FORBIDDEN</c>.
/// </summary>
internal sealed class ApplicationAccessRequirement : IAuthorizationRequirement
{
    public static readonly ApplicationAccessRequirement Instance = new();
}
