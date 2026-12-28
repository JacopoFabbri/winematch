using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using WineMatch.ServiceDefaults.Logging;
using LogEventInfo = NLog.LogEventInfo;

namespace WineMatch.ServiceDefaults.Tests;

[CollectionDefinition(nameof(ConsoleOutput), DisableParallelization = true)]
public sealed class ConsoleOutput;

/// <summary>Redirects the console, so it runs alone.</summary>
[Collection(nameof(ConsoleOutput))]
public sealed partial class LoggingTests
{
    [Fact]
    public void JsonLayout_WritesOneEcsObjectPerEvent()
    {
        var layout = LoggingExtensions.LayoutOf(LogFormat.Json, "WineMatch.Test");
        var logEvent = LogEventInfo.Create(NLog.LogLevel.Error, "WineMatch.Test.Logger", new InvalidOperationException("boom"), null, "Title {TitleId} failed", [42]);

        var line = layout.Render(logEvent);
        using var json = JsonDocument.Parse(line);
        var root = json.RootElement;

        Assert.DoesNotContain('\n', line);
        Assert.True(root.TryGetProperty("@timestamp", out _));
        Assert.Equal("Error", root.GetProperty("log.level").GetString());
        Assert.Equal("Title 42 failed", root.GetProperty("message").GetString());
        Assert.Equal("WineMatch.Test", root.GetProperty("service").GetProperty("name").GetString());
        Assert.Equal("System.InvalidOperationException", root.GetProperty("error").GetProperty("type").GetString());
    }

    [Theory]
    [InlineData(null, "Development", LogFormat.Text)]
    [InlineData(null, "Production", LogFormat.Json)]
    [InlineData("json", "Development", LogFormat.Json)]
    [InlineData("Text", "Production", LogFormat.Text)]
    public void Format_ComesFromConfiguration_ElseFromTheEnvironment(string? configured, string environment, LogFormat expected)
    {
        var host = new HostEnvironmentStub { EnvironmentName = environment };

        Assert.Equal(expected, LoggingExtensions.FormatOf(configured, host));
    }

    [Fact]
    public async Task HealthProbes_AreNotLogged_OtherRequestsAre()
    {
        var marker = Guid.NewGuid().ToString("N");
        var output = new StringWriter();
        var original = Console.Out;
        Console.SetOut(output);
        try
        {
            await using (var app = await StartAsync(marker))
            {
                var client = app.GetTestClient();
                var ct = TestContext.Current.CancellationToken;
                await client.GetAsync(ServiceDefaultsExtensions.HealthEndpointPath, ct);
                await client.GetAsync(ServiceDefaultsExtensions.AlivenessEndpointPath, ct);
                await client.GetAsync("/work", ct);
            }
        }
        finally
        {
            Console.SetOut(original);
        }

        var lines = output.ToString().Split('\n');
        Assert.DoesNotContain(lines, line => line.Contains($"probe {marker}", StringComparison.Ordinal));
        var work = Assert.Single(lines, line => line.Contains($"work {marker}", StringComparison.Ordinal));
        using var json = JsonDocument.Parse(work);
        Assert.Equal("Info", json.RootElement.GetProperty("log.level").GetString());
    }

    private static async Task<WebApplication> StartAsync(string marker)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        builder.AddServiceDefaults();
        builder.Services.AddSingleton(new Marker(marker));
        builder.Services.AddHealthChecks().AddCheck<LoggingCheck>("logging", tags: ["live"]);

        var app = builder.Build();
        app.UseServiceDefaults();
        app.MapGet("/work", static (ILogger<LoggingTests> logger, Marker marker) =>
        {
            LogWork(logger, marker.Value);
            return "ok";
        });

        await app.StartAsync(TestContext.Current.CancellationToken);
        return app;
    }

    private sealed record Marker(string Value);

    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Information, Message = "work {Marker}")]
    private static partial void LogWork(ILogger logger, string marker);

    [LoggerMessage(Level = Microsoft.Extensions.Logging.LogLevel.Warning, Message = "probe {Marker}")]
    private static partial void LogProbe(ILogger logger, string marker);

    /// <summary>Logs like the database check of the readiness probe.</summary>
    private sealed class LoggingCheck(ILogger<LoggingCheck> logger, Marker marker) : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            LogProbe(logger, marker.Value);
            return Task.FromResult(HealthCheckResult.Healthy());
        }
    }

    private sealed class HostEnvironmentStub : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
