using System.Net;
using System.Net.Http.Json;
using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.Tests;

public sealed class BlockApiTests : IClassFixture<ProfilesFactory>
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

    public BlockApiTests(ProfilesFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Block_RemovesTheFollowsBothWays_WithdrawsTheRequest_AndStopsNewOnes()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (await NewProfileAsync("Anna"), await NewProfileAsync("Bruno"));
        (await client.PutAsync($"internal/follows/users/{anna}/following/{bruno}", null, Ct)).EnsureSuccessStatusCode();
        (await client.PostAsync($"internal/follows/users/{bruno}/requests/{anna}/accept", null, Ct)).EnsureSuccessStatusCode();
        (await client.PutAsync($"internal/follows/users/{bruno}/following/{anna}", null, Ct)).EnsureSuccessStatusCode();

        var blocked = await client.PutAsync($"internal/blocks/users/{anna}/blocked/{bruno}", null, Ct);
        var again = await client.PutAsync($"internal/blocks/users/{anna}/blocked/{bruno}", null, Ct);
        var relation = await client.GetFromJsonAsync<RelationView>($"internal/follows/relation?viewerId={anna}&ownerId={bruno}", Json.Options, Ct);
        var follow = await client.PutAsync($"internal/follows/users/{bruno}/following/{anna}", null, Ct);
        var annaIds = await client.GetFromJsonAsync<BlockedIds>($"internal/blocks/users/{anna}/ids", Json.Options, Ct);
        var brunoIds = await client.GetFromJsonAsync<BlockedIds>($"internal/blocks/users/{bruno}/ids", Json.Options, Ct);
        var list = await client.GetFromJsonAsync<BlockPage>($"internal/blocks/users/{anna}/blocked", Json.Options, Ct);

        Assert.Equal(HttpStatusCode.NoContent, blocked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        Assert.Equal(new RelationView("None", "None", false), relation);
        Assert.Equal(ErrorCodes.ProfileNotFound, await ProblemReader.CodeAsync(follow));
        Assert.Equal(new[] { bruno }, annaIds!.Blocked);
        Assert.Empty(annaIds.BlockedBy);
        Assert.Equal(new[] { anna }, brunoIds!.BlockedBy);
        Assert.Equal(("Bruno", 1), (Assert.Single(list!.Items).DisplayName, list.Total));
        Assert.Contains(_factory.Publisher.Messages.OfType<FollowRequestWithdrawn>(), m => m.FollowerId == bruno && m.FolloweeId == anna);
    }

    [Fact]
    public async Task Unblock_AllowsFollowingAgain_AndSelfBlockIsRejected()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (await NewProfileAsync("Anna"), await NewProfileAsync("Bruno"));
        await client.PutAsync($"internal/blocks/users/{bruno}/blocked/{anna}", null, Ct);

        var unblocked = await client.DeleteAsync($"internal/blocks/users/{bruno}/blocked/{anna}", Ct);
        var follow = await client.PutAsync($"internal/follows/users/{anna}/following/{bruno}", null, Ct);
        var self = await client.PutAsync($"internal/blocks/users/{anna}/blocked/{anna}", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, unblocked.StatusCode);
        Assert.Equal(HttpStatusCode.OK, follow.StatusCode);
        Assert.Equal(ErrorCodes.BlockSelf, await ProblemReader.CodeAsync(self));
    }

    [Fact]
    public async Task DeleteUserData_RemovesTheBlocksBothWays()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla) = (await NewProfileAsync("Anna"), await NewProfileAsync("Bruno"), await NewProfileAsync("Carla"));
        await client.PutAsync($"internal/blocks/users/{anna}/blocked/{bruno}", null, Ct);
        await client.PutAsync($"internal/blocks/users/{carla}/blocked/{anna}", null, Ct);

        var deletion = await (await client.DeleteAsync($"internal/profiles/users/{anna}/data", Ct)).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);
        var carlaIds = await client.GetFromJsonAsync<BlockedIds>($"internal/blocks/users/{carla}/ids", Json.Options, Ct);

        Assert.Equal(2, deletion!.Blocks);
        Assert.Empty(carlaIds!.Blocked);
    }

    [Fact]
    public async Task SearchByName_FindsTheOthers_NeverYourselfNorABlockedPerson_AndNeedsTwoLetters()
    {
        var client = _factory.CreateClient();
        var (me, zelda, zeldina, anselda) = (await NewProfileAsync("Zelda Io"), await NewProfileAsync("Zelda"), await NewProfileAsync("Zeldina"), await NewProfileAsync("Anzelda"));
        var (blocked, blocker) = (await NewProfileAsync("Zelda Uno"), await NewProfileAsync("Zelda Due"));
        await client.PutAsync($"internal/blocks/users/{me}/blocked/{blocked}", null, Ct);
        await client.PutAsync($"internal/blocks/users/{blocker}/blocked/{me}", null, Ct);

        var found = await client.GetFromJsonAsync<List<ProfileMatch>>($"internal/profiles/users/{me}/search?q=%20zELd%20", Json.Options, Ct);
        var tooShort = await client.GetFromJsonAsync<List<ProfileMatch>>($"internal/profiles/users/{me}/search?q=z", Json.Options, Ct);

        // Who starts with the text first.
        Assert.Equal([zelda, zeldina, anselda], found!.Select(m => m.UserId));
        Assert.Equal("Milano", found![0].CityName);
        Assert.Empty(tooShort!);
    }

    private async Task<string> NewProfileAsync(string name)
    {
        var userId = $"{name.ToLowerInvariant().Replace(' ', '-')}-{Guid.NewGuid():N}";
        var request = new SaveProfileRequest(name, new DateOnly(1995, 3, 2), null, Milano, null);
        (await _factory.CreateClient().PutAsJsonAsync($"internal/profiles/{userId}", request, Json.Options, Ct)).EnsureSuccessStatusCode();
        return userId;
    }
}
