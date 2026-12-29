using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Production: after creating Prova and Prova2 in the Keycloak console, the admin loads their data once. Idempotent:
/// calling it again adds only what is missing and moves the sample events already over some weeks ahead.
/// </summary>
[ApiController]
[Route("api/v1/admin/test-accounts")]
[Authorize(Policy = WineMatchPolicies.Admin)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AdminTestAccountsController : V1ControllerBase
{
    private readonly IProfilesClient _profiles;
    private readonly ITestAccountSocialSeedSubService _social;
    private readonly ITestAccountEventSeedSubService _events;
    private readonly IV1Mapper _mapper;

    public AdminTestAccountsController(IProfilesClient profiles, ITestAccountSocialSeedSubService social, ITestAccountEventSeedSubService events, IV1Mapper mapper)
    {
        _profiles = profiles;
        _social = social;
        _events = events;
        _mapper = mapper;
    }

    /// <summary>Profiles, cards and mutual follow first; then the placeholder photos, sample posts and sample events.</summary>
    [HttpPost]
    public async Task<TestAccountsResult> Seed(TestAccountsV1Request request, CancellationToken ct)
    {
        var profiles = _mapper.ToTestAccountsResult(await _profiles.SeedTestAccountsAsync(_mapper.ToTestAccounts(request), ct));
        var social = await _social.SeedAsync(request.ProvaUserId, request.Prova2UserId, ct);
        var events = await _events.SeedAsync(request.ProvaUserId, request.Prova2UserId, ct);
        return profiles with { Photos = social.Photos, Posts = social.Posts, Events = events.Events };
    }
}
