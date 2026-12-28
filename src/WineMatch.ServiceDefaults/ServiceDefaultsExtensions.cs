using System.Net;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Polly;
using Polly.Retry;
using Polly.Timeout;

namespace WineMatch.ServiceDefaults;

/// <summary>
/// Common bootstrap shared by every service: NLog, telemetry, health checks, service discovery,
/// resilient HTTP clients, ProblemDetails with stable error codes and enums serialized as strings.
/// </summary>
public static class ServiceDefaultsExtensions
{
    public const string HealthEndpointPath = "/health";
    public const string AlivenessEndpointPath = "/alive";

    private const string LiveTag = "live";
    private const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        // NLog first: it clears the default providers, then OpenTelemetry adds its own (Aspire dashboard).
        builder.AddNLogging();
        builder.ConfigureOpenTelemetry();

        builder.Services.AddHealthChecks()
            .AddCheck("self", Healthy, [LiveTag]);

        builder.Services.AddServiceDiscovery();
        builder.Services.ConfigureHttpClientDefaults(ConfigureHttpClient);

        builder.Services.AddProblemDetails();
        builder.Services.AddSingleton<IConfigureOptions<ProblemDetailsOptions>, ProblemDetailsConfigurator>();
        builder.Services.AddExceptionHandler<WineMatchExceptionHandler>();

        // Enums travel as their names, both in minimal APIs and in MVC controllers.
        builder.Services.ConfigureHttpJsonOptions(AddEnumConverter);
        builder.Services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(AddEnumConverter);

        return builder;
    }

    public static WebApplication UseServiceDefaults(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        // Health endpoints are always mapped: Kubernetes probes need them in production too.
        // The public Ingress never routes them.
        app.MapHealthChecks(HealthEndpointPath).AllowAnonymous();
        app.MapHealthChecks(AlivenessEndpointPath, new HealthCheckOptions { Predicate = IsLiveCheck }).AllowAnonymous();

        return app;
    }

    private static void ConfigureOpenTelemetry<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var telemetry = builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithTracing(tracing => tracing
                .AddSource(builder.Environment.ApplicationName)
                .AddAspNetCoreInstrumentation(o => o.Filter = IsNotHealthRequest)
                .AddHttpClientInstrumentation());

        if (!string.IsNullOrWhiteSpace(builder.Configuration[OtlpEndpointKey]))
        {
            telemetry.UseOtlpExporter();
        }
    }

    private static void ConfigureHttpClient(IHttpClientBuilder http)
    {
        http.AddStandardResilienceHandler(ConfigureResilience);
        http.AddServiceDiscovery();
    }

    /// <summary>
    /// The standard policies, without a retry after an attempt that ran out of time: a call that slow is a busy service
    /// (a heavy query), and asking again would only add the same work to it. For the same reason a 504 (a service that
    /// gave up on its own slow work) is not retried. Network errors and the other 5xx are still retried.
    /// </summary>
    private static void ConfigureResilience(HttpStandardResilienceOptions options)
    {
        options.Retry.ShouldHandle = ShouldRetry;
    }

    internal static ValueTask<bool> ShouldRetry(RetryPredicateArguments<HttpResponseMessage> args)
    {
        var retry = args.Outcome.Exception is not TimeoutRejectedException
            && args.Outcome.Result?.StatusCode != HttpStatusCode.GatewayTimeout
            && HttpClientResiliencePredicates.IsTransient(args.Outcome);
        return ValueTask.FromResult(retry);
    }

    private static void AddEnumConverter(Microsoft.AspNetCore.Http.Json.JsonOptions options)
    {
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    }

    private static void AddEnumConverter(Microsoft.AspNetCore.Mvc.JsonOptions options)
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    }

    private static HealthCheckResult Healthy()
    {
        return HealthCheckResult.Healthy();
    }

    private static bool IsLiveCheck(HealthCheckRegistration registration)
    {
        return registration.Tags.Contains(LiveTag);
    }

    /// <summary>A request of the health probes: not traced and not logged.</summary>
    internal static bool IsHealthRequest(HttpContext context)
    {
        return context.Request.Path.StartsWithSegments(HealthEndpointPath)
        || context.Request.Path.StartsWithSegments(AlivenessEndpointPath);
    }

    private static bool IsNotHealthRequest(HttpContext context)
    {
        return !IsHealthRequest(context);
    }
}
