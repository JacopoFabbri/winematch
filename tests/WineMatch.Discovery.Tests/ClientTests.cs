using System.Net;
using System.Text;
using WineMatch.Discovery.Clients.IMPL;
using WineMatch.Discovery.Models;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Discovery.Tests;

/// <summary>The real clients against a stub handler: paths, escaping, and the JSON exactly as the services write it.</summary>
public sealed class ClientTests
{
    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task Profiles_Snapshot_EscapesTheId_AndReadsEnumsAsStrings()
    {
        var stub = new StubHandler("""{"userId":"a/b","countryCode":"IT","cityOsmId":"R1","cityName":"Milano","birthDate":"1990-05-12","gender":"NonBinary","changedAt":"2026-12-28T10:00:00.123456+00:00","entries":[{"userId":"a/b","drinkId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","category":"Beer","position":1,"score":88}]}""");
        var client = new ProfilesClient(new HttpClient(stub) { BaseAddress = new Uri("http://profiles/") });

        var snapshot = await client.GetSnapshotAsync("a/b", Ct);

        Assert.Equal("/internal/profiles/a%2Fb/discovery", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal("NonBinary", snapshot.Gender);
        Assert.Equal(DrinkCategory.Beer, snapshot.Entries[0].Category);
    }

    [Fact]
    public async Task Profiles_Changes_SendsTheCursorRoundTrip()
    {
        var stub = new StubHandler("""{"items":[]}""");
        var client = new ProfilesClient(new HttpClient(stub) { BaseAddress = new Uri("http://profiles/") });
        var at = new DateTimeOffset(2026, 12, 28, 10, 0, 0, 123, TimeSpan.Zero);

        await client.ListChangesAsync(SyncCursor.Start("p") with { ChangedAt = at, UserId = "u+1" }, 100, Ct);

        var query = System.Web.HttpUtility.ParseQueryString(stub.Last!.RequestUri!.Query);
        Assert.Equal(at, DateTimeOffset.Parse(query["afterChangedAt"]!, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("u+1", query["afterUserId"]);
        Assert.Equal("100", query["limit"]);
    }

    [Fact]
    public async Task Profiles_NotFound_KeepsTheCode()
    {
        var stub = new StubHandler("""{"title":"Not Found","status":404,"code":"PROFILE_NOT_FOUND","traceId":"x"}""", HttpStatusCode.NotFound, "application/problem+json");
        var client = new ProfilesClient(new HttpClient(stub) { BaseAddress = new Uri("http://profiles/") });

        var ex = await Assert.ThrowsAsync<WineMatchException>(() => client.GetSnapshotAsync("u", Ct));

        Assert.Equal(ErrorCodes.ProfileNotFound, ex.Code);
    }

    [Fact]
    public async Task Catalog_Batch_PostsTheIds_AndIgnoresTheOtherFields()
    {
        var stub = new StubHandler("""[{"id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","category":"Wine","name":"Barolo","producer":"X","style":"Barolo DOCG","country":"IT","region":"Piemonte","abv":14.0,"status":"Approved"}]""");
        var client = new CatalogClient(new HttpClient(stub) { BaseAddress = new Uri("http://catalog/") });

        var drinks = await client.GetManyAsync([Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab")], Ct);

        Assert.Equal("/internal/drinks/batch", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Contains("\"ids\":[\"6d6fefc5-cb95-5cce-957b-968bf463f6ab\"]", stub.Body, StringComparison.Ordinal);
        Assert.Equal("Barolo DOCG", Assert.Single(drinks).Style);
    }

    private sealed class StubHandler(string body, HttpStatusCode status = HttpStatusCode.OK, string mediaType = "application/json") : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }

        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Last = request;
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        }
    }
}
