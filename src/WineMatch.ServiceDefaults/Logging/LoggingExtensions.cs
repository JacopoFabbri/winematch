using Elastic.CommonSchema.NLog;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.Config;
using NLog.Filters;
using NLog.Layouts;
using NLog.Targets;
using NLog.Web;

namespace WineMatch.ServiceDefaults.Logging;

/// <summary>
/// NLog for every service, configured here and not in a file per project: one event per line on the console,
/// ECS JSON in production (collected by the cluster and sent to Loki), plain text in development.
/// The levels stay those of <c>Logging:LogLevel</c>; the requests of the health probes are never logged.
/// </summary>
public static class LoggingExtensions
{
    /// <summary><c>Text</c> or <c>Json</c>; when missing, Json everywhere but in Development.</summary>
    public const string FormatKey = "Logging:Format";

    private const string ConsoleTargetName = "console";

    private const string TextLayout =
        "${longdate} ${level:uppercase=true:padding=-5} ${logger} ${message}"
        + "${onexception:inner=${newline}${exception:format=tostring}}";

    internal static TBuilder AddNLogging<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        var format = FormatOf(builder.Configuration[FormatKey], builder.Environment);
        var serviceName = builder.Environment.ApplicationName;

        builder.Services.AddHttpContextAccessor();
        builder.Logging.ClearProviders();
        builder.Logging.AddNLogWeb(NewOptions(), services => NewLogFactory(services, format, serviceName));
        return builder;
    }

    internal static LogFormat FormatOf(string? configured, IHostEnvironment environment)
    {
        if (Enum.TryParse<LogFormat>(configured, ignoreCase: true, out var format))
        {
            return format;
        }

        return environment.IsDevelopment() ? LogFormat.Text : LogFormat.Json;
    }

    internal static Layout LayoutOf(LogFormat format, string serviceName)
    {
        return format switch
        {
            LogFormat.Text => Layout.FromString(TextLayout),
            _ => new EcsLayout
            {
                ApmServiceName = serviceName,
                IncludeScopeProperties = true,
                IncludeEventProperties = true,
            },
        };
    }

    /// <summary>The single rule of every service: everything that passes the levels of Microsoft.Extensions.Logging, but the probes.</summary>
    internal static LoggingConfiguration NewConfiguration(LogFactory factory, Target output, IHttpContextAccessor http)
    {
        var probes = new ProbeLogFilter(http);
        var rule = new LoggingRule("*", NLog.LogLevel.Trace, output) { FilterDefaultAction = FilterResult.Log };
        rule.Filters.Add(new WhenMethodFilter(probes.Check));

        var configuration = new LoggingConfiguration(factory);
        configuration.AddTarget(output);
        configuration.LoggingRules.Add(rule);
        return configuration;
    }

    private static LogFactory NewLogFactory(IServiceProvider services, LogFormat format, string serviceName)
    {
        // One factory per host, not the global LogManager: tests start several hosts in the same process.
        var factory = new LogFactory();
        var output = new ConsoleTarget(ConsoleTargetName) { Layout = LayoutOf(format, serviceName) };
        factory.Configuration = NewConfiguration(factory, output, services.GetRequiredService<IHttpContextAccessor>());
        return factory;
    }

    private static NLogAspNetCoreOptions NewOptions()
    {
        return new()
        {
            // The levels are those of Logging:LogLevel, as with the default providers.
            RemoveLoggerFactoryFilter = false,
            ReplaceLoggerFactory = false,
            ShutdownOnDispose = true,
        };
    }
}
