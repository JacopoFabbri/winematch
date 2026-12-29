using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Models;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

/// <summary>Label photos: copied from the open sources, uploaded by the proposer or an admin, served by visibility.</summary>
public sealed class LabelImageTests
{
    private static readonly JsonSerializerOptions Json = CreateJson();

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task Fetch_StoresAllowedImages_AndRecordsTheOthersAsFailures()
    {
        await using var factory = new ApiFactory();
        var good = factory.Catalog.Add(DrinkCategory.Beer, "Importata", "Pending", listed: false);
        var foreign = factory.Catalog.Add(DrinkCategory.Beer, "Altro sito", "Pending", listed: false);
        var broken = factory.Catalog.Add(DrinkCategory.Beer, "Rotta", "Pending", listed: false);
        var commons = factory.Catalog.Add(DrinkCategory.Wine, "Da Commons", "Pending", listed: false);
        factory.Catalog.PendingLabelImages.Add(new CatalogLabelImageTask(good.Id, "https://images.openfoodfacts.org/good.jpg", 0));
        factory.Catalog.PendingLabelImages.Add(new CatalogLabelImageTask(foreign.Id, "https://example.com/label.jpg", 0));
        factory.Catalog.PendingLabelImages.Add(new CatalogLabelImageTask(broken.Id, "https://upload.wikimedia.org/broken.jpg", 1));
        // Regression: Commons gives its 960 px copies on thumb.wikimedia.org.
        factory.Catalog.PendingLabelImages.Add(new CatalogLabelImageTask(commons.Id, "https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ab/W.jpg/960px-W.jpg?utm_source=commons.wikimedia.org", 0));
        factory.OpenGraph.AddImage("https://thumb.wikimedia.org/wikipedia/commons/thumb/a/ab/W.jpg/960px-W.jpg?utm_source=commons.wikimedia.org", new DownloadedImage(Png(700, 1000), "image/png"));
        factory.OpenGraph.AddImage("https://images.openfoodfacts.org/good.jpg", new DownloadedImage(Png(600, 900), "image/png"));
        factory.OpenGraph.AddImage("https://example.com/label.jpg", new DownloadedImage(Png(600, 900), "image/png"));
        factory.OpenGraph.AddImage("https://upload.wikimedia.org/broken.jpg", new DownloadedImage([1, 2, 3], "image/jpeg"));

        await using var scope = factory.Services.CreateAsyncScope();
        var handled = await scope.ServiceProvider.GetRequiredService<ILabelImageService>().FetchPendingAsync(Ct);

        Assert.Equal(4, handled);
        Assert.Equal([good.Id, commons.Id], factory.Catalog.LabelImages.Select(i => factory.Catalog.LabelImageDrinks[i.ImageId]));
        var set = factory.Catalog.LabelImages[0];
        Assert.False(set.FromUser);
        Assert.Equal([foreign.Id, broken.Id], factory.Catalog.LabelImageFailures);
        Assert.Contains($"label-photos/{good.Id:N}/{set.ImageId:N}/full.webp", factory.Files.Files.Keys);
        Assert.Contains($"label-photos/{good.Id:N}/{set.ImageId:N}/thumb.webp", factory.Files.Files.Keys);
        Assert.Empty(factory.Catalog.PendingLabelImages);
    }

    [Fact]
    public async Task Upload_ByTheProposerWhileInReview_ReplacesThePhoto_AndOnlyTheProposerSeesIt()
    {
        await using var factory = new ApiFactory();
        var proposed = await ReadAsync<DrinkResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/drinks/proposals", "anna", JsonContent.Create(new { category = "Wine", name = "Vino di Anna", producer = "Cantina" })));

        var first = await ReadAsync<DrinkResult>(await SendAsync(factory, HttpMethod.Post, $"/api/v1/drinks/{proposed.Id}/label", "anna", Image(Png(600, 900))));
        var second = await ReadAsync<DrinkResult>(await SendAsync(factory, HttpMethod.Post, $"/api/v1/drinks/{proposed.Id}/label", "anna", Image(Png(500, 800))));
        var byOther = await SendAsync(factory, HttpMethod.Post, $"/api/v1/drinks/{proposed.Id}/label", "bruno", Image(Png(500, 800)));
        var fileByOwner = await SendAsync(factory, HttpMethod.Get, second.Image!.ThumbUrl, "anna");
        var fileByOther = await SendAsync(factory, HttpMethod.Get, second.Image.ThumbUrl, "bruno");
        var drinkByOther = await SendAsync(factory, HttpMethod.Get, $"/api/v1/drinks/{proposed.Id}", "bruno");

        Assert.NotNull(first.Image);
        Assert.NotEqual(first.Image.Url, second.Image.Url);
        Assert.Null(second.Image.Credit);
        Assert.Equal(2, factory.Files.Files.Keys.Count(k => k.StartsWith($"label-photos/{proposed.Id:N}/", StringComparison.Ordinal)));
        Assert.Equal(HttpStatusCode.NotFound, byOther.StatusCode);
        Assert.Equal("DRINK_NOT_FOUND", await CodeAsync(byOther));
        Assert.Equal(HttpStatusCode.OK, fileByOwner.StatusCode);
        Assert.Equal("image/webp", fileByOwner.Content.Headers.ContentType!.MediaType);
        Assert.Contains("immutable", fileByOwner.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, fileByOther.StatusCode);
        Assert.Equal("DRINK_LABEL_NOT_FOUND", await CodeAsync(fileByOther));
        Assert.Equal(HttpStatusCode.NotFound, drinkByOther.StatusCode);
    }

    [Fact]
    public async Task Upload_AfterTheReview_OnlyAnAdmin_AndAListedDrinkIsSeenByEveryone()
    {
        await using var factory = new ApiFactory();
        var proposed = await ReadAsync<DrinkResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/drinks/proposals", "anna", JsonContent.Create(new { category = "Beer", name = "Birra di Anna", producer = "Birrificio" })));
        await ReadAsync<DrinkResult>(await SendAsync(factory, HttpMethod.Post, $"/api/v1/admin/drinks/{proposed.Id}/review", "admin", JsonContent.Create(new { decision = "Approve" }), WineMatchRoles.Admin));

        var byProposer = await SendAsync(factory, HttpMethod.Post, $"/api/v1/drinks/{proposed.Id}/label", "anna", Image(Png(600, 900)));
        var byAdmin = await ReadAsync<DrinkResult>(await SendAsync(factory, HttpMethod.Post, $"/api/v1/drinks/{proposed.Id}/label", "admin", Image(Png(600, 900)), WineMatchRoles.Admin));
        var byOther = await SendAsync(factory, HttpMethod.Get, byAdmin.Image!.Url, "bruno");
        var wrongVariant = await SendAsync(factory, HttpMethod.Get, byAdmin.Image.Url.Replace("/full", "/huge", StringComparison.Ordinal), "bruno");

        Assert.Equal(HttpStatusCode.Conflict, byProposer.StatusCode);
        Assert.Equal("DRINK_NOT_PENDING", await CodeAsync(byProposer));
        Assert.True(byAdmin.Listed);
        Assert.Equal(HttpStatusCode.OK, byOther.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, wrongVariant.StatusCode);
    }

    [Fact]
    public async Task ImportedListedDrink_ShowsTheCreditOfItsSource()
    {
        await using var factory = new ApiFactory();
        var drink = factory.Catalog.Add(DrinkCategory.Amaro, "Amaro importato", "Pending", listed: true) with
        {
            Source = "Wikidata",
            ImageId = Guid.NewGuid(),
            ImageCredit = "Jan",
            ImageLicense = "CC BY-SA 4.0",
            ImagePage = "https://commons.wikimedia.org/wiki/File:Amaro.jpg",
        };
        factory.Catalog.Replace(drink);

        var found = await ReadAsync<DrinkPageResult>(await SendAsync(factory, HttpMethod.Get, "/api/v1/drinks?q=importato", "bruno"));
        var pending = await SendAsync(factory, HttpMethod.Get, "/api/v1/admin/drinks/pending?origin=Import", "admin", null, WineMatchRoles.Admin);

        var item = Assert.Single(found.Items);
        Assert.Equal("Pending", item.Status);
        Assert.True(item.Listed);
        Assert.Equal("Wikidata", item.Source);
        Assert.Equal(new DrinkImageResult($"/api/v1/drinks/{drink.Id:D}/labels/{drink.ImageId:D}/full", $"/api/v1/drinks/{drink.Id:D}/labels/{drink.ImageId:D}/thumb", "Jan", "CC BY-SA 4.0", "https://commons.wikimedia.org/wiki/File:Amaro.jpg"), item.Image);
        Assert.Equal(HttpStatusCode.OK, pending.StatusCode);
        Assert.Equal("Import", factory.Catalog.LastPendingOrigin);
    }

    [Fact]
    public async Task FailedPhotos_OnlyAnAdminCountsAndRequeuesThem()
    {
        await using var factory = new ApiFactory();
        factory.Catalog.FailedLabelImages = 3;

        var byUser = await SendAsync(factory, HttpMethod.Post, "/api/v1/admin/drinks/label-images/failed/requeue", "anna");
        var count = await ReadAsync<LabelImageFailuresResult>(await SendAsync(factory, HttpMethod.Get, "/api/v1/admin/drinks/label-images/failed", "admin", null, WineMatchRoles.Admin));
        var requeued = await ReadAsync<LabelImageFailuresResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/admin/drinks/label-images/failed/requeue", "admin", null, WineMatchRoles.Admin));

        Assert.Equal(HttpStatusCode.Forbidden, byUser.StatusCode);
        Assert.Equal(3, count.Count);
        Assert.Equal(3, requeued.Count);
        Assert.Equal(0, factory.Catalog.FailedLabelImages);
    }

    private static ByteArrayContent Image(byte[] bytes)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return content;
    }

    private static byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.DarkRed);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static async Task<HttpResponseMessage> SendAsync(ApiFactory factory, HttpMethod method, string path, string userId, HttpContent? content = null, params string[] roles)
    {
        var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Add("Cookie", factory.SessionCookie(userId, roles));
        request.Headers.Add("X-CSRF", "1");
        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }

    private static async Task<string?> CodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return body.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    private static JsonSerializerOptions CreateJson()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
