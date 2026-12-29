using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using WineMatch.Api.Models.Security;
using WineMatch.Api.Options;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Security;

/// <summary>
/// Request limits of the public API: a general cap by client network and one policy for each costly endpoint
/// (<see cref="RateLimitPolicies"/>). Admin endpoints and health checks have no limit.
/// </summary>
public static class GatewayRateLimiterExtensions
{
    /// <summary>The login is a page navigation, not a fetch: the browser goes back to the site, which shows the error.</summary>
    internal const string LoginLimitedRedirect = "/login?error=" + ErrorCodes.RateLimited;

    private const string LoginPath = "/api/v1/auth/login";
    private const string PublicPath = "/api";
    private const string AdminPath = "/api/v1/admin";
    private const string Unlimited = "";
    private const string UserPrefix = "user:";
    private const string NetworkPrefix = "network:";

    public static IServiceCollection AddGatewayRateLimiter(this IServiceCollection services)
    {
        services.AddOptions<RateLimitsOptions>()
            .BindConfiguration(RateLimitsOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddRateLimiter();
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitsOptions>>(Configure);
        return services;
    }

    private static void Configure(RateLimiterOptions limiter, IOptions<RateLimitsOptions> options)
    {
        var limits = options.Value;
        var minute = TimeSpan.FromMinutes(1);
        limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => GeneralCap(context, limits.NetworkPerMinute, minute));
        limiter.AddPolicy(RateLimitPolicies.Upload, context => Window(UserKey(context), limits.UploadsPerMinute, minute));
        limiter.AddPolicy(RateLimitPolicies.Export, context => Window(UserKey(context), limits.ExportsPerHour, TimeSpan.FromHours(1)));
        limiter.AddPolicy(RateLimitPolicies.PlaceSearch, context => Window(UserKey(context), limits.PlaceSearchesPerMinute, minute));
        limiter.AddPolicy(RateLimitPolicies.PeopleSearch, context => Window(UserKey(context), limits.PeopleSearchesPerMinute, minute));
        limiter.AddPolicy(RateLimitPolicies.CspReport, context => Window(NetworkKey(context), limits.CspReportsPerMinute, minute));
        limiter.OnRejected = RejectAsync;
    }

    private static RateLimitPartition<string> GeneralCap(HttpContext context, int limit, TimeSpan window)
    {
        var path = context.Request.Path;
        if (!path.StartsWithSegments(PublicPath) || path.StartsWithSegments(AdminPath))
        {
            return RateLimitPartition.GetNoLimiter(Unlimited);
        }

        return Window(NetworkKey(context), limit, window);
    }

    private static RateLimitPartition<string> Window(string key, int limit, TimeSpan window)
    {
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = window });
    }

    private static string UserKey(HttpContext context)
    {
        var userId = context.User.FindFirstValue(WineMatchClaims.Subject);
        return userId is null ? NetworkKey(context) : UserPrefix + userId;
    }

    private static string NetworkKey(HttpContext context)
    {
        return NetworkPrefix + ClientNetwork.From(context.Connection.RemoteIpAddress).Key;
    }

    private static async ValueTask RejectAsync(OnRejectedContext rejected, CancellationToken ct)
    {
        var context = rejected.HttpContext;
        if (context.Request.Path.Equals(LoginPath, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Redirect(LoginLimitedRedirect);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        var problem = new ProblemDetails { Status = StatusCodes.Status429TooManyRequests };
        problem.Extensions[ProblemDetailsExtensionKeys.Code] = ErrorCodes.RateLimited;
        if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            context.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
            problem.Extensions[ProblemDetailsExtensionKeys.RetryAfterSeconds] = seconds;
        }

        var problems = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }
}
