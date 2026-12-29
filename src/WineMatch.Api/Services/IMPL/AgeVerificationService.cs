using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Services.IMPL;

public sealed partial class AgeVerificationService : IAgeVerificationService
{
    private readonly IProfilesClient _profiles;
    private readonly IIdentityAdminClient _identity;
    private readonly ISuspensionSubService _suspensions;
    private readonly ILogger<AgeVerificationService> _logger;

    public AgeVerificationService(IProfilesClient profiles, IIdentityAdminClient identity, ISuspensionSubService suspensions, ILogger<AgeVerificationService> logger)
    {
        _profiles = profiles;
        _identity = identity;
        _suspensions = suspensions;
        _logger = logger;
    }

    public async Task DeclareAsync(string userId, DeclareAgeV1Request request, CancellationToken ct)
    {
        // The declaration grants the role: a suspended account must not get it back this way.
        await _suspensions.EnsureActiveAsync(userId, ct);
        // Without the admin API the role could not be granted after saving: better not to start.
        await _identity.EnsureAvailableAsync(ct);
        await _profiles.DeclareAgeAsync(userId, new DeclareAgeDto(request.BirthDate, request.Adult), ct);
        await _identity.AddRealmRoleAsync(userId, WineMatchRoles.User, ct);
        LogDeclared(userId);
    }

    public Task<AgeDeclarationDto> GetAsync(string userId, CancellationToken ct)
    {
        return _profiles.GetAgeDeclarationAsync(userId, ct);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Adult age declared by {UserId}: user role granted")]
    private partial void LogDeclared(string userId);
}
