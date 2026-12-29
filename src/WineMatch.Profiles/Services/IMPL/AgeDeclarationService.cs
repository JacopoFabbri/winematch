using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.Services.IMPL;

public sealed class AgeDeclarationService : IAgeDeclarationService
{
    private readonly IAgeDeclarationSubService _declarations;
    private readonly TimeProvider _time;

    public AgeDeclarationService(IAgeDeclarationSubService declarations, TimeProvider time)
    {
        _declarations = declarations;
        _time = time;
    }

    public Task<AgeDeclaration> DeclareAsync(string userId, DeclareAgeRequest request, CancellationToken ct)
    {
        return _declarations.DeclareAsync(userId, request, _time.GetUtcNow(), ct);
    }

    public Task<AgeDeclaration> GetAsync(string userId, CancellationToken ct)
    {
        return _declarations.GetAsync(userId, ct);
    }
}
