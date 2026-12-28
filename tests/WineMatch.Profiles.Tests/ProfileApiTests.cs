using System.Net;
using System.Net.Http.Json;
using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Tests;

public sealed class ProfileApiTests : IClassFixture<ProfilesFactory>
{
    private static readonly City Milano = new("R44915", "Milano", "Lombardia", "it", 45.46, 9.19);

    private readonly ProfilesFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public ProfileApiTests(ProfilesFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_WithoutProfile_IsNotFound()
    {
        var response = await _factory.CreateClient().GetAsync("internal/profiles/nobody", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("PROFILE_NOT_FOUND", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Save_ThenGet_ReturnsTheCleanedProfile()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();
        var request = new SaveProfileRequest("  Giulia ", new DateOnly(1995, 3, 2), Gender.Woman, Milano, "  Amo i rossi.  ");

        (await client.PutAsJsonAsync($"internal/profiles/{userId}", request, Json.Options, Ct)).EnsureSuccessStatusCode();
        var profile = await client.GetFromJsonAsync<ProfileView>($"internal/profiles/{userId}", Json.Options, Ct);

        Assert.Equal("Giulia", profile!.DisplayName);
        Assert.Equal("IT", profile.City.CountryCode);
        Assert.Equal("Amo i rossi.", profile.Bio);
        Assert.Equal(Gender.Woman, profile.Gender);
    }

    [Fact]
    public async Task Save_Minor_IsRejectedOnTheBirthDate()
    {
        var client = _factory.CreateClient();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var request = new SaveProfileRequest("Luca", today.AddYears(-18).AddDays(1), null, Milano, null);

        var response = await client.PutAsJsonAsync($"internal/profiles/{NewUser()}", request, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"key\":\"birthDate\"", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Save_EighteenToday_IsAccepted()
    {
        var client = _factory.CreateClient();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var request = new SaveProfileRequest("Luca", today.AddYears(-18), null, Milano, null);

        var response = await client.PutAsJsonAsync($"internal/profiles/{NewUser()}", request, Json.Options, Ct);

        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Save_MissingFields_ListsEveryProblem()
    {
        var client = _factory.CreateClient();
        var request = new SaveProfileRequest(null, null, null, Milano with { CountryCode = "ITA" }, new string('x', Profile.BioMaxLength + 1));

        var response = await client.PutAsJsonAsync($"internal/profiles/{NewUser()}", request, Json.Options, Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"key\":\"displayName\"", body, StringComparison.Ordinal);
        Assert.Contains("\"key\":\"birthDate\"", body, StringComparison.Ordinal);
        Assert.Contains("\"key\":\"city\"", body, StringComparison.Ordinal);
        Assert.Contains("\"key\":\"bio\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TestAccounts_SeedTwice_AddsOnlyTheFirstTime()
    {
        var client = _factory.CreateClient();
        var request = new TestAccountsRequest(NewUser(), NewUser());

        var first = await (await client.PostAsJsonAsync("internal/profiles/test-accounts", request, Json.Options, Ct)).Content.ReadFromJsonAsync<TestAccountsResult>(Json.Options, Ct);
        var second = await (await client.PostAsJsonAsync("internal/profiles/test-accounts", request, Json.Options, Ct)).Content.ReadFromJsonAsync<TestAccountsResult>(Json.Options, Ct);

        Assert.Equal(2, first!.Profiles);
        Assert.True(first.Entries > 0);
        Assert.True(first.Vintages > 0);
        Assert.Equal(new TestAccountsResult(0, 0, 0), second);
        var prova = await client.GetFromJsonAsync<ProfileView>($"internal/profiles/{request.ProvaUserId}", Json.Options, Ct);
        Assert.Equal("Prova", prova!.DisplayName);
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }
}
