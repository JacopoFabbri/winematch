using WineMatch.Api.Clients.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Clients.IMPL;

/// <summary>No provider configured: the check cannot start.</summary>
public sealed class UnavailableAgeCheckClient : IAgeCheckClient
{
    public Task<Uri> StartAsync(string state, Uri callback, CancellationToken ct)
    {
        throw Unavailable();
    }

    public Task<bool> IsAdultAsync(IQueryCollection callbackQuery, CancellationToken ct)
    {
        throw Unavailable();
    }

    private static WineMatchException Unavailable()
    {
        return new WineMatchException(ErrorCodes.AgeVerificationUnavailable, "No age verification provider is configured.", StatusCodes.Status503ServiceUnavailable);
    }
}
