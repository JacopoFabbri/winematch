using System.Net;
using Polly;
using Polly.Retry;

namespace WineMatch.ServiceDefaults.Tests;

public sealed class RetryPolicyTests
{
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.InternalServerError, true)]
    [InlineData(HttpStatusCode.GatewayTimeout, false)]
    [InlineData(HttpStatusCode.NotFound, false)]
    public async Task Status_IsRetriedOnlyWhenAskingAgainCanHelp(HttpStatusCode status, bool retried)
    {
        using var response = new HttpResponseMessage(status);
        var context = ResilienceContextPool.Shared.Get(TestContext.Current.CancellationToken);
        var args = new RetryPredicateArguments<HttpResponseMessage>(context, Outcome.FromResult(response), 0);

        var retry = await ServiceDefaultsExtensions.ShouldRetry(args);
        ResilienceContextPool.Shared.Return(context);

        Assert.Equal(retried, retry);
    }
}
