using System.Net;
using System.Net.Http.Json;
using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Tests;

public sealed class AgeDeclarationApiTests : IClassFixture<ProfilesFactory>
{
    private readonly ProfilesFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    private static DateOnly Today
    {
        get
        {
            return DateOnly.FromDateTime(DateTime.UtcNow);
        }
    }

    public AgeDeclarationApiTests(ProfilesFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Declaration_IsSaved_AndANewOneReplacesIt()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();

        await DeclareAsync(client, userId, Today.AddYears(-40), adult: true);
        var second = await DeclareAsync(client, userId, Today.AddYears(-25), adult: true);
        var saved = await client.GetFromJsonAsync<AgeDeclaration>(Url(userId), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(Today.AddYears(-25), saved!.BirthDate);
    }

    [Fact]
    public async Task Minor_Future_MissingDate_OrBoxNotTicked_AreFieldProblems_AndNothingIsSaved()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();

        var minor = await DeclareAsync(client, userId, Today.AddYears(-18).AddDays(1), adult: true);
        var future = await DeclareAsync(client, userId, Today.AddDays(1), adult: true);
        var both = await DeclareAsync(client, userId, null, adult: false);

        Assert.Equal(["birthDate"], await ProblemReader.ProblemKeysAsync(minor));
        Assert.Equal(["birthDate"], await ProblemReader.ProblemKeysAsync(future));
        Assert.Equal(["birthDate", "adult"], await ProblemReader.ProblemKeysAsync(both));
        var missing = await client.GetAsync(Url(userId), Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("AGE_DECLARATION_NOT_FOUND", await ProblemReader.CodeAsync(missing));
    }

    [Fact]
    public async Task Declaration_GoesWithTheUserData()
    {
        var client = _factory.CreateClient();
        var userId = NewUser();
        await DeclareAsync(client, userId, Today.AddYears(-30), adult: true);

        var deletion = await (await client.DeleteAsync($"internal/profiles/users/{userId}/data", Ct)).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);

        Assert.Equal(1, deletion!.AgeDeclarations);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Url(userId), Ct)).StatusCode);
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    private static string Url(string userId)
    {
        return $"internal/profiles/users/{userId}/age-declaration";
    }

    private static Task<HttpResponseMessage> DeclareAsync(HttpClient client, string userId, DateOnly? birthDate, bool adult)
    {
        return client.PutAsJsonAsync(Url(userId), new DeclareAgeRequest(birthDate, adult), Json.Options, Ct);
    }
}
