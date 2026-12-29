using WineMatch.Api.Clients.INT;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Services.IMPL;

public sealed partial class AgeVerificationService : IAgeVerificationService
{
    private readonly IAgeCheckClient _provider;
    private readonly IIdentityAdminClient _identity;
    private readonly IAgeVerificationStateSubService _state;
    private readonly ILogger<AgeVerificationService> _logger;

    public AgeVerificationService(IAgeCheckClient provider, IIdentityAdminClient identity, IAgeVerificationStateSubService state, ILogger<AgeVerificationService> logger)
    {
        _provider = provider;
        _identity = identity;
        _state = state;
        _logger = logger;
    }

    public async Task<Uri> StartAsync(string userId, Uri callback, CancellationToken ct)
    {
        // Without the admin API the role could not be granted at the end: better not to start.
        await _identity.EnsureAvailableAsync(ct);
        return await _provider.StartAsync(_state.Create(userId), callback, ct);
    }

    public async Task<bool> CompleteAsync(string userId, string? state, IQueryCollection callbackQuery, CancellationToken ct)
    {
        _state.EnsureValid(state, userId);
        if (!await _provider.IsAdultAsync(callbackQuery, ct))
        {
            LogRefused(userId);
            return false;
        }

        await _identity.AddRealmRoleAsync(userId, WineMatchRoles.User, ct);
        LogVerified(userId);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Age verified for {UserId}: user role granted")]
    private partial void LogVerified(string userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Age verification refused for {UserId}")]
    private partial void LogRefused(string userId);
}
