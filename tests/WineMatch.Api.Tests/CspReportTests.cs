using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using WineMatch.Api.Models.Security;
using WineMatch.Api.SubServices.IMPL;

namespace WineMatch.Api.Tests;

public sealed class CspReportTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task LegacyReport_GivesDirective_BlockedOriginAndPath_AndPagePath_WithoutQueries()
    {
        const string body = """
            {"csp-report":{"document-uri":"https://winematch.example/it/profile/u1?tab=x","violated-directive":"script-src-elem",
            "effective-directive":"script-src-elem","blocked-uri":"https://evil.example/x.js?token=secret"}}
            """;

        var violation = await ReadAsync(body);

        Assert.Equal(new CspViolation("script-src-elem", "https://evil.example/x.js", "/it/profile/u1"), violation);
    }

    [Fact]
    public async Task ReportingApiReport_IsRead_AndKeywordsStayAsTheyAre()
    {
        const string body = """
            [{"type":"csp-violation","url":"https://winematch.example/it/","body":{"documentURL":"https://winematch.example/it/scan",
            "effectiveDirective":"script-src-attr","blockedURL":"inline"}}]
            """;

        var violation = await ReadAsync(body);

        Assert.Equal(new CspViolation("script-src-attr", "inline", "/it/scan"), violation);
    }

    [Fact]
    public async Task NotJson_Empty_Unknown_OrTooLarge_IsIgnored()
    {
        Assert.Null(await ReadAsync("not json"));
        Assert.Null(await ReadAsync(string.Empty));
        Assert.Null(await ReadAsync("""{"other":1}"""));
        Assert.Null(await ReadAsync("{\"csp-report\":{\"x\":\"" + new string('a', CspReportSubService.MaxBytes) + "\"}}"));
    }

    [Fact]
    public async Task LongFields_AreCut()
    {
        var violation = await ReadAsync("{\"csp-report\":{\"effective-directive\":\"" + new string('d', 500) + "\"}}");

        Assert.Equal(CspReportSubService.MaxFieldLength, violation!.Directive.Length);
        Assert.Equal(("unknown", "unknown"), (violation.Blocked, violation.Page));
    }

    [Fact]
    public async Task Endpoint_TakesReportsWithoutSessionOrCsrfHeader_ButOtherPostsStillNeedTheHeader()
    {
        var client = factory.CreateNoRedirectClient();
        var report = new StringContent("""{"csp-report":{"effective-directive":"img-src","blocked-uri":"https://x.example/a.png"}}""", Encoding.UTF8, "application/csp-report");

        var accepted = await client.PostAsync("/api/v1/csp-reports", report, Ct);
        // Positive control: the same request elsewhere is refused for the missing header.
        var refused = await client.PostAsync("/api/v1/account/delete", new StringContent("{}", Encoding.UTF8, "application/json"), Ct);

        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Contains("CSRF_HEADER_MISSING", await refused.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    private static async Task<CspViolation?> ReadAsync(string body)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(body));
        return await new CspReportSubService(NullLogger<CspReportSubService>.Instance).ReadAsync(stream, Ct);
    }
}
