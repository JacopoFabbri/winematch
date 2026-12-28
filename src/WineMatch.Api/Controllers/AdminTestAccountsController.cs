using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Production: after creating Prova and Prova2 in the Keycloak console, the admin loads their data once. Idempotent:
/// calling it again adds only what is missing.
/// </summary>
[ApiController]
[Route("api/v1/admin/test-accounts")]
[Authorize(Policy = WineMatchPolicies.Admin)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AdminTestAccountsController : V1ControllerBase
{
    private readonly IProfilesClient _profiles;
    private readonly IV1Mapper _mapper;

    public AdminTestAccountsController(IProfilesClient profiles, IV1Mapper mapper)
    {
        _profiles = profiles;
        _mapper = mapper;
    }

    [HttpPost]
    public async Task<TestAccountsResult> Seed(TestAccountsV1Request request, CancellationToken ct)
    {
        return _mapper.ToTestAccountsResult(await _profiles.SeedTestAccountsAsync(_mapper.ToTestAccounts(request), ct));
    }
}
