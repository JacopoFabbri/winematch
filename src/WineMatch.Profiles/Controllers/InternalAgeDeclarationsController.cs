using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.Controllers;

/// <summary>The 18+ self-declaration: the gateway saves it here, then grants the user role.</summary>
[ApiController]
[Route("internal/profiles/users/{userId}/age-declaration")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalAgeDeclarationsController : ControllerBase
{
    private readonly IAgeDeclarationService _declarations;

    public InternalAgeDeclarationsController(IAgeDeclarationService declarations)
    {
        _declarations = declarations;
    }

    [HttpPut]
    public Task<AgeDeclaration> Declare(string userId, DeclareAgeRequest request, CancellationToken ct)
    {
        return _declarations.DeclareAsync(userId, request, ct);
    }

    [HttpGet]
    public Task<AgeDeclaration> Get(string userId, CancellationToken ct)
    {
        return _declarations.GetAsync(userId, ct);
    }
}
