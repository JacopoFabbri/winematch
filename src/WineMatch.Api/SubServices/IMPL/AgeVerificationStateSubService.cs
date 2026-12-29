using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using WineMatch.Api.Options;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class AgeVerificationStateSubService : IAgeVerificationStateSubService
{
    private const string Purpose = "WineMatch.AgeVerification.State";

    private readonly ITimeLimitedDataProtector _protector;
    private readonly AgeVerificationOptions _options;

    public AgeVerificationStateSubService(IDataProtectionProvider protection, IOptions<AgeVerificationOptions> options)
    {
        _protector = protection.CreateProtector(Purpose).ToTimeLimitedDataProtector();
        _options = options.Value;
    }

    public string Create(string userId)
    {
        return _protector.Protect(userId, _options.StateLifetime);
    }

    public void EnsureValid(string? state, string userId)
    {
        string owner;
        try
        {
            owner = string.IsNullOrEmpty(state) ? string.Empty : _protector.Unprotect(state);
        }
        catch (CryptographicException)
        {
            owner = string.Empty;
        }

        if (!string.Equals(owner, userId, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.AgeVerificationStateInvalid, "The age verification state is invalid, expired or of another user.", StatusCodes.Status400BadRequest);
        }
    }
}
