using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

/// <summary>Endpoints protected by the fallback, admin and account policies, only present in the tests.</summary>
[ApiController]
[Route("api/v1/test")]
public sealed class ProtectedTestController : ControllerBase
{
    [HttpGet("protected")]
    public IActionResult Read() => Ok();

    [HttpPost("protected")]
    public IActionResult Write() => Ok();

    [HttpGet("admin")]
    [Authorize(Policy = WineMatchPolicies.Admin)]
    public IActionResult Admin() => Ok();

    [HttpGet("account")]
    [Authorize(Policy = WineMatchPolicies.Account)]
    public IActionResult Account() => Ok();
}
