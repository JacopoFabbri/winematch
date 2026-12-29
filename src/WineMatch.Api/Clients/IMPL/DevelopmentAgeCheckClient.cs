using Microsoft.AspNetCore.WebUtilities;
using WineMatch.Api.Clients.INT;

namespace WineMatch.Api.Clients.IMPL;

/// <summary>
/// Development only (registered only in the Development environment): goes straight back to the callback saying
/// "adult", so the flow after the check can be tried without a provider.
/// </summary>
public sealed class DevelopmentAgeCheckClient : IAgeCheckClient
{
    internal const string OutcomeKey = "outcome";
    internal const string AdultOutcome = "adult";
    private const string StateKey = "state";

    public Task<Uri> StartAsync(string state, Uri callback, CancellationToken ct)
    {
        var url = QueryHelpers.AddQueryString(callback.ToString(), new Dictionary<string, string?> { [StateKey] = state, [OutcomeKey] = AdultOutcome });
        return Task.FromResult(new Uri(url));
    }

    public Task<bool> IsAdultAsync(IQueryCollection callbackQuery, CancellationToken ct)
    {
        return Task.FromResult(string.Equals(callbackQuery[OutcomeKey], AdultOutcome, StringComparison.Ordinal));
    }
}
