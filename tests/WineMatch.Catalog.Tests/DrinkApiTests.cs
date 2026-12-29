using Microsoft.Extensions.DependencyInjection;
using WineMatch.ServiceDefaults.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.Tests;

public sealed class DrinkApiTests : IClassFixture<CatalogFactory>
{
    private static readonly JsonSerializerOptions Json = CreateJson();

    private readonly CatalogFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public DrinkApiTests(CatalogFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Proposal_IsPendingAndNotSearchable_UntilApproved()
    {
        var client = _factory.CreateClient();
        var id = Guid.NewGuid();
        var name = "Rosso di prova " + id.ToString("N")[..8];

        var proposed = await Propose(client, id, name);
        Assert.Equal(DrinkStatus.Pending, proposed.Status);
        Assert.Equal(0, (await Search(client, name)).Total);

        var review = await client.PostAsJsonAsync($"internal/drinks/{id}/review", new ReviewDrinkRequest(ReviewDecision.Approve), Json, Ct);
        review.EnsureSuccessStatusCode();

        var found = await Search(client, name);
        Assert.Equal(id, Assert.Single(found.Items).Id);
    }

    [Fact]
    public async Task Proposal_SameIdTwice_ReturnsTheFirst()
    {
        var client = _factory.CreateClient();
        var id = Guid.NewGuid();

        await Propose(client, id, "Primo nome");
        var again = await Propose(client, id, "Secondo nome");

        Assert.Equal("Primo nome", again.Name);
    }

    [Fact]
    public async Task Proposal_InvalidFields_ListsEveryProblem()
    {
        var client = _factory.CreateClient();
        var request = new ProposeDrinkRequest(Guid.NewGuid(), "user-1", DrinkCategory.Beer, " ", null, null, "ITA", null, 120m);

        var response = await client.PostAsJsonAsync("internal/drinks/proposals", request, Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("VALIDATION_FAILED", body, StringComparison.Ordinal);
        Assert.Contains("\"key\":\"name\"", body, StringComparison.Ordinal);
        Assert.Contains("\"key\":\"country\"", body, StringComparison.Ordinal);
        Assert.Contains("\"key\":\"abv\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Review_Twice_IsAConflict()
    {
        var client = _factory.CreateClient();
        var id = Guid.NewGuid();
        await Propose(client, id, "Bianco da rifiutare");

        var first = await client.PostAsJsonAsync($"internal/drinks/{id}/review", new ReviewDrinkRequest(ReviewDecision.Reject), Json, Ct);
        var second = await client.PostAsJsonAsync($"internal/drinks/{id}/review", new ReviewDrinkRequest(ReviewDecision.Approve), Json, Ct);

        first.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("DRINK_NOT_PENDING", await second.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Review_UnknownDrink_IsNotFound()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync($"internal/drinks/{Guid.NewGuid()}/review", new ReviewDrinkRequest(ReviewDecision.Approve), Json, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("DRINK_NOT_FOUND", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Batch_ReturnsAnyStatus_AndSkipsUnknownIds()
    {
        var client = _factory.CreateClient();
        var id = Guid.NewGuid();
        await Propose(client, id, "Amaro in attesa");

        var response = await client.PostAsJsonAsync("internal/drinks/batch", new DrinkBatchRequest([id, Guid.NewGuid()]), Json, Ct);
        var drinks = await response.Content.ReadFromJsonAsync<List<DrinkView>>(Json, Ct);

        Assert.Equal(id, Assert.Single(drinks!).Id);
    }

    [Fact]
    public async Task Batch_TooManyIds_IsRejected()
    {
        var client = _factory.CreateClient();
        var ids = Enumerable.Range(0, DrinkBatchRequest.MaxIds + 1).Select(_ => Guid.NewGuid()).ToList();

        var response = await client.PostAsJsonAsync("internal/drinks/batch", new DrinkBatchRequest(ids), Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LabelMatches_EmptyText_IsValidationFailed_AndUnknownLabel_IsAnEmptyList()
    {
        var client = _factory.CreateClient();

        var empty = await client.PostAsJsonAsync("internal/drinks/label-matches", new LabelMatchRequest(" ", null), Json, Ct);
        var unknown = await client.PostAsJsonAsync("internal/drinks/label-matches", new LabelMatchRequest("Qwertyuiop zxcvbnm 2015 12% vol", DrinkCategory.Wine), Json, Ct);
        var result = await unknown.Content.ReadFromJsonAsync<LabelMatchResult>(Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Contains("VALIDATION_FAILED", await empty.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Empty(result!.Items);
        Assert.Equal((2015, 12m), (result.Vintage, result.Abv));
    }

    [Fact]
    public async Task DeleteUserData_RemovesPending_AndKeepsApprovedWithoutProposer()
    {
        var client = _factory.CreateClient();
        var userId = "user-" + Guid.NewGuid().ToString("N");
        var pending = Guid.NewGuid();
        var approved = Guid.NewGuid();
        await Propose(client, pending, "Da cancellare", userId);
        await Propose(client, approved, "Da tenere", userId);
        await client.PostAsJsonAsync($"internal/drinks/{approved}/review", new ReviewDrinkRequest(ReviewDecision.Approve), Json, Ct);

        var response = await client.DeleteAsync($"internal/drinks/users/{userId}/data", Ct);
        var result = await response.Content.ReadFromJsonAsync<UserDataDeletion>(Json, Ct);

        Assert.Equal(new UserDataDeletion(1, 1), result);
        Assert.Null(await _factory.Drinks.GetAsync(pending, Ct));
        Assert.Null((await _factory.Drinks.GetAsync(approved, Ct))!.ProposedBy);
    }

    [Fact]
    public async Task ImportedDrink_IsSearchable_OnceItsPhotoIsStored()
    {
        var client = _factory.CreateClient();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var candidate = new ImportCandidate(DrinkSource.OpenFoodFacts, "off:" + tag, DrinkCategory.Beer, "Importata " + tag, "Birrificio", null, "https://images.openfoodfacts.org/" + tag + ".jpg", "Open Food Facts", "CC BY-SA 3.0", "https://world.openfoodfacts.org/product/" + tag, null);
        var drink = Drink.Imported(Guid.NewGuid(), candidate, DateTimeOffset.UtcNow);
        await _factory.Drinks.AddImportedAsync([drink], Ct);
        Assert.Equal(0, (await Search(client, tag)).Total);

        var pending = await client.GetFromJsonAsync<LabelImageTaskList>("internal/drinks/label-images/pending?limit=50", Json, Ct);
        Assert.Contains(pending!.Items, t => t.DrinkId == drink.Id && t.SourceUrl == candidate.ImageUrl);

        var imageId = Guid.NewGuid();
        var set = await client.PutAsJsonAsync($"internal/drinks/{drink.Id}/label-image", new SetLabelImageRequest(imageId, false), Json, Ct);
        set.EnsureSuccessStatusCode();
        Assert.Null((await set.Content.ReadFromJsonAsync<LabelImageChange>(Json, Ct))!.PreviousImageId);

        var found = Assert.Single((await Search(client, tag)).Items);
        Assert.True(found.Listed);
        Assert.Equal(imageId, found.ImageId);
        Assert.Equal("CC BY-SA 3.0", found.ImageLicense);
        Assert.Equal(DrinkStatus.Pending, found.Status);

        var failure = await client.PostAsync($"internal/drinks/{Guid.NewGuid()}/label-image/failures", null, Ct);
        Assert.Equal(HttpStatusCode.NoContent, failure.StatusCode);
        var missing = await client.PutAsJsonAsync($"internal/drinks/{Guid.NewGuid()}/label-image", new SetLabelImageRequest(imageId, true), Json, Ct);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task FailedLabelImages_AreCounted_AndGoBackInTheQueue()
    {
        var client = _factory.CreateClient();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var candidate = new ImportCandidate(DrinkSource.OpenFoodFacts, "off:f" + tag, DrinkCategory.Beer, "Fallita " + tag, "Birrificio", null, "https://images.openfoodfacts.org/f" + tag + ".jpg", "Open Food Facts", "CC BY-SA 3.0", null, null);
        var drink = Drink.Imported(Guid.NewGuid(), candidate, DateTimeOffset.UtcNow);
        await _factory.Drinks.AddImportedAsync([drink], Ct);
        for (var i = 0; i < Drink.MaxImageAttempts; i++)
        {
            (await client.PostAsync($"internal/drinks/{drink.Id}/label-image/failures", null, Ct)).EnsureSuccessStatusCode();
        }

        var failed = await client.GetFromJsonAsync<LabelImageFailures>("internal/drinks/label-images/failed", Json, Ct);
        var requeue = await client.PostAsync("internal/drinks/label-images/failed/requeue", null, Ct);
        var requeued = await requeue.Content.ReadFromJsonAsync<LabelImageFailures>(Json, Ct);
        var after = await client.GetFromJsonAsync<LabelImageFailures>("internal/drinks/label-images/failed", Json, Ct);
        var pending = await client.GetFromJsonAsync<LabelImageTaskList>("internal/drinks/label-images/pending?limit=50", Json, Ct);

        Assert.True(failed!.Count >= 1);
        Assert.True(requeued!.Count >= 1);
        Assert.Equal(0, after!.Count);
        Assert.Contains(pending!.Items, t => t.DrinkId == drink.Id && t.Attempts == 0);
    }

    [Fact]
    public async Task PendingQueue_FiltersByOrigin()
    {
        var client = _factory.CreateClient();
        var tag = Guid.NewGuid().ToString("N")[..8];
        await Propose(client, Guid.NewGuid(), "Proposta " + tag);
        var candidate = new ImportCandidate(DrinkSource.Wikidata, "wd:Q" + tag, DrinkCategory.Amaro, "Amaro " + tag, null, "IT", null, null, null, null, null);
        await _factory.Drinks.AddImportedAsync([Drink.Imported(Guid.NewGuid(), candidate, DateTimeOffset.UtcNow)], Ct);

        var users = await client.GetFromJsonAsync<DrinkPage>("internal/drinks/pending?origin=User&pageSize=50", Json, Ct);
        var imports = await client.GetFromJsonAsync<DrinkPage>("internal/drinks/pending?origin=Import&pageSize=50", Json, Ct);

        Assert.All(users!.Items, d => Assert.Equal(DrinkSource.User, d.Source));
        Assert.All(imports!.Items, d => Assert.True(Drink.IsImported(d.Source)));
        Assert.Contains(imports.Items, d => d.Name == "Amaro " + tag);
    }

    [Fact]
    public async Task Correct_PendingDrink_ChangesItsFieldsAndTheSearch_AndKeepsTheImportedName()
    {
        var client = _factory.CreateClient();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var drink = await ImportAsync(DrinkSource.OpenFoodFacts, "off:c" + tag, "birra rumorosa " + tag);

        var response = await client.PutAsJsonAsync($"internal/drinks/{drink.Id}", new CorrectDrinkRequest(DrinkCategory.Amaro, " Pulita " + tag, null, "de"), Json, Ct);
        response.EnsureSuccessStatusCode();
        await client.PutAsJsonAsync($"internal/drinks/{drink.Id}", new CorrectDrinkRequest(DrinkCategory.Amaro, "Pulitissima " + tag, null, "de"), Json, Ct);
        await client.PostAsJsonAsync($"internal/drinks/{drink.Id}/review", new ReviewDrinkRequest(ReviewDecision.Approve), Json, Ct);

        var view = await response.Content.ReadFromJsonAsync<DrinkView>(Json, Ct);
        Assert.Equal((DrinkCategory.Amaro, "Pulita " + tag, null, "DE", DrinkStatus.Pending), (view!.Category, view.Name, view.Producer, view.Country, view.Status));
        Assert.Equal(drink.Id, Assert.Single((await Search(client, "pulitissima " + tag)).Items).Id);
        Assert.Equal("birra rumorosa " + tag, (await _factory.Drinks.GetAsync(drink.Id, Ct))!.ImportedName);
    }

    [Fact]
    public async Task Correct_InvalidReviewedOrUnknown_IsRefused()
    {
        var client = _factory.CreateClient();
        var id = Guid.NewGuid();
        await Propose(client, id, "Da correggere");
        var valid = new CorrectDrinkRequest(DrinkCategory.Wine, "Corretto", null, null);

        var invalid = await client.PutAsJsonAsync($"internal/drinks/{id}", valid with { Name = " " }, Json, Ct);
        var unknown = await client.PutAsJsonAsync($"internal/drinks/{Guid.NewGuid()}", valid, Json, Ct);
        await client.PostAsJsonAsync($"internal/drinks/{id}/review", new ReviewDrinkRequest(ReviewDecision.Approve), Json, Ct);
        var reviewed = await client.PutAsJsonAsync($"internal/drinks/{id}", valid, Json, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains("\"key\":\"name\"", await invalid.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, reviewed.StatusCode);
        Assert.Contains("DRINK_NOT_PENDING", await reviewed.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Correct_UsedDrink_KeepsItsCategory_ButTheNameChanges()
    {
        var client = _factory.CreateClient();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var drink = await ImportAsync(DrinkSource.OpenFoodFacts, "off:u" + tag, "Usata " + tag);
        await _factory.Drinks.SetUseCountAsync(drink.Id, posts: false, 1, DateTimeOffset.UtcNow, Ct);

        var category = await client.PutAsJsonAsync($"internal/drinks/{drink.Id}", new CorrectDrinkRequest(DrinkCategory.Wine, "Usata " + tag, null, null), Json, Ct);
        var name = await client.PutAsJsonAsync($"internal/drinks/{drink.Id}", new CorrectDrinkRequest(DrinkCategory.Beer, "Nuova " + tag, null, null), Json, Ct);

        Assert.Equal(HttpStatusCode.Conflict, category.StatusCode);
        Assert.Contains("DRINK_CATEGORY_IN_USE", await category.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, name.StatusCode);
    }

    [Theory]
    [InlineData("Seed", HttpStatusCode.BadRequest)]
    [InlineData("User", HttpStatusCode.BadRequest)]
    [InlineData("Wikidata", HttpStatusCode.NoContent)]
    public async Task StopSource_OnlyForTheImportedOnes(string source, HttpStatusCode expected)
    {
        await using var factory = new CatalogFactory();

        var response = await factory.CreateClient().PostAsync($"internal/drink-sources/{source}/stop", null, Ct);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("IOpenFoodFactsClient")]
    [InlineData("IWikidataClient")]
    public void OpenSourceClients_HaveNoStandardResilience(string clientName)
    {
        // Regression: the 10 s attempt timeout of the service defaults made the Wikidata import fail.
        var handlers = _factory.Services.GetRequiredService<IHttpMessageHandlerFactory>();

        Assert.DoesNotContain(HandlerNames(handlers, clientName), n => n.Contains("Resilience", StringComparison.Ordinal));
        Assert.Contains(HandlerNames(handlers, "any-internal-client"), n => n.Contains("Resilience", StringComparison.Ordinal));
    }

    private static List<string> HandlerNames(IHttpMessageHandlerFactory handlers, string clientName)
    {
        HttpMessageHandler? handler = handlers.CreateHandler(clientName);
        var names = new List<string>();
        while (handler is DelegatingHandler delegating)
        {
            names.Add(delegating.GetType().Name);
            handler = delegating.InnerHandler;
        }

        return names;
    }

    private async Task<Drink> ImportAsync(DrinkSource source, string externalId, string name)
    {
        var candidate = new ImportCandidate(source, externalId, DrinkCategory.Beer, name, "Birrificio", null, null, null, null, null, null);
        var drink = Drink.Imported(Guid.NewGuid(), candidate, DateTimeOffset.UtcNow);
        await _factory.Drinks.AddImportedAsync([drink], Ct);
        return drink;
    }

    private static async Task<DrinkView> Propose(HttpClient client, Guid id, string name, string userId = "user-1")
    {
        var request = new ProposeDrinkRequest(id, userId, DrinkCategory.Wine, name, "Cantina", "Rosso", "it", "Toscana", 13.5m);
        var response = await client.PostAsJsonAsync("internal/drinks/proposals", request, Json, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DrinkView>(Json, Ct))!;
    }

    private static async Task<DrinkPage> Search(HttpClient client, string text)
    {
        return (await client.GetFromJsonAsync<DrinkPage>("internal/drinks?q=" + Uri.EscapeDataString(text), Json, Ct))!;
    }

    private static JsonSerializerOptions CreateJson()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
