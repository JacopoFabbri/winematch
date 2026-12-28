using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.ServiceDefaults.Tests;

public sealed class ErrorHandlingTests
{
    private static readonly string[] Problems = ["x"];

    [Fact]
    public async Task KnownException_BecomesProblemWithCodeStatusAndExtensions()
    {
        await using var app = await StartAsync(Environments.Production, static () =>
            throw new WineMatchException("TEST_CODE", "Technical reason", StatusCodes.Status409Conflict,
                new Dictionary<string, object?> { ["problems"] = Problems }));

        var response = await app.GetTestClient().GetAsync("/fail", TestContext.Current.CancellationToken);
        var problem = await ReadProblemAsync(response);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("TEST_CODE", problem.GetProperty("code").GetString());
        Assert.Equal("Technical reason", problem.GetProperty("detail").GetString());
        Assert.Equal(JsonValueKind.Array, problem.GetProperty("problems").ValueKind);
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task UnexpectedException_InProduction_HidesMessage()
    {
        await using var app = await StartAsync(Environments.Production, static () => throw new InvalidOperationException("secret detail"));

        var response = await app.GetTestClient().GetAsync("/fail", TestContext.Current.CancellationToken);
        var problem = await ReadProblemAsync(response);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(ErrorCodes.InternalError, problem.GetProperty("code").GetString());
        Assert.DoesNotContain("secret detail", problem.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnexpectedException_InDevelopment_ShowsMessage()
    {
        await using var app = await StartAsync(Environments.Development, static () => throw new InvalidOperationException("visible detail"));

        var response = await app.GetTestClient().GetAsync("/fail", TestContext.Current.CancellationToken);
        var problem = await ReadProblemAsync(response);

        Assert.Equal("visible detail", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnknownRoute_GetsProblemWithNotFoundCode()
    {
        await using var app = await StartAsync(Environments.Production, static () => "ok");

        var response = await app.GetTestClient().GetAsync("/missing", TestContext.Current.CancellationToken);
        var problem = await ReadProblemAsync(response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ErrorCodes.NotFound, problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task AliveEndpoint_IsHealthy()
    {
        await using var app = await StartAsync(Environments.Production, static () => "ok");

        var response = await app.GetTestClient().GetAsync(ServiceDefaultsExtensions.AlivenessEndpointPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(StatusCodes.Status400BadRequest, ErrorCodes.ValidationFailed)]
    [InlineData(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated)]
    [InlineData(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden)]
    [InlineData(StatusCodes.Status404NotFound, ErrorCodes.NotFound)]
    [InlineData(StatusCodes.Status429TooManyRequests, ErrorCodes.RateLimited)]
    [InlineData(StatusCodes.Status503ServiceUnavailable, ErrorCodes.ServiceUnavailable)]
    [InlineData(StatusCodes.Status500InternalServerError, ErrorCodes.InternalError)]
    public void CodeForStatus_MapsFrameworkStatuses(int status, string expected) =>
        Assert.Equal(expected, ProblemDetailsConfigurator.CodeForStatus(status));

    private static async Task<WebApplication> StartAsync(string environment, Func<string> failEndpoint)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.AddServiceDefaults();

        var app = builder.Build();
        app.UseServiceDefaults();
        app.MapGet("/fail", failEndpoint);

        await app.StartAsync(TestContext.Current.CancellationToken);
        return app;
    }

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }
}
