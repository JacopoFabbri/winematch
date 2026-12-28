using System.Net;
using System.Text;
using System.Text.Json;
using WineMatch.ServiceDefaults.Clients;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.ServiceDefaults.Tests;

public sealed class DownstreamClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Success_DeserializesWithEnumsAsStrings()
    {
        var client = NewClient(_ => Json(HttpStatusCode.OK, """{"name":"x","color":"Blue"}"""));

        var result = await client.GetThingAsync(Ct);

        Assert.Equal(new Thing("x", Color.Blue), result);
    }

    [Fact]
    public async Task Problem_BecomesExceptionWithSameCodeStatusAndExtensions()
    {
        var client = NewClient(_ => Json(
            HttpStatusCode.Gone,
            """{"status":410,"detail":"expired","code":"INVITE_EXPIRED","traceId":"t","problems":[{"key":"a","code":"B"}]}"""));

        var error = await Assert.ThrowsAsync<WineMatchException>(() => client.GetThingAsync(Ct));

        Assert.Equal("INVITE_EXPIRED", error.Code);
        Assert.Equal(410, error.StatusCode);
        Assert.Equal("expired", error.Message);
        Assert.Equal(["problems"], error.Extensions.Keys);
        Assert.Equal(JsonValueKind.Array, Assert.IsType<JsonElement>(error.Extensions["problems"]).ValueKind);
    }

    [Fact]
    public async Task ErrorWithoutProblemBody_GetsCodeFromStatus()
    {
        var client = NewClient(_ => new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("<html>") });

        var error = await Assert.ThrowsAsync<WineMatchException>(() => client.GetThingAsync(Ct));

        Assert.Equal(ErrorCodes.NotFound, error.Code);
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task Unreachable_BecomesServiceUnavailable()
    {
        var client = NewClient(_ => throw new HttpRequestException("connection refused"));

        var error = await Assert.ThrowsAsync<WineMatchException>(() => client.GetThingAsync(Ct));

        Assert.Equal(ErrorCodes.ServiceUnavailable, error.Code);
        Assert.Equal(503, error.StatusCode);
    }

    [Fact]
    public async Task CallerCancellation_IsNotReportedAsUnavailable()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var client = NewClient(_ => throw new TaskCanceledException());

        await Assert.ThrowsAsync<TaskCanceledException>(() => client.GetThingAsync(cts.Token));
    }

    private static TestClient NewClient(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        new(new HttpClient(new DelegateHandler(respond)) { BaseAddress = new Uri("http://service.test/") });

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/problem+json") };

    public enum Color
    {
        Red,
        Blue,
    }

    public sealed record Thing(string Name, Color Color);

    private sealed class TestClient(HttpClient http) : DownstreamClient(http)
    {
        public Task<Thing> GetThingAsync(CancellationToken ct) => GetAsync<Thing>("things/1", ct);
    }

    private sealed class DelegateHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
