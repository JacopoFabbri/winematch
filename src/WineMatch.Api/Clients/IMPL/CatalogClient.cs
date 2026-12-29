using System.Text.Json;
using System.Globalization;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.ServiceDefaults.Clients;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Clients.IMPL;

public sealed class CatalogClient : DownstreamClient, ICatalogClient
{
    private const string Base = "internal/drinks";
    private const string Sources = "internal/drink-sources/";

    public CatalogClient(HttpClient http) : base(http)
    {
    }

    public Task<CatalogDrinkPage> SearchAsync(string? text, DrinkCategory? category, int? page, int? pageSize, CancellationToken ct)
    {
        var query = Query(("q", text), ("category", category?.ToString()), ("page", Number(page)), ("pageSize", Number(pageSize)));
        return GetAsync<CatalogDrinkPage>(Base + query, ct);
    }

    public Task<CatalogDrink> GetAsync(Guid id, CancellationToken ct)
    {
        return GetAsync<CatalogDrink>($"{Base}/{id:D}", ct);
    }

    public async Task<IReadOnlyList<CatalogDrink>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await PostAsync<CatalogBatchRequest, List<CatalogDrink>>(Base + "/batch", new CatalogBatchRequest(ids), ct);
    }

    public Task<CatalogLabelMatchResult> MatchLabelAsync(CatalogLabelMatchRequest request, CancellationToken ct)
    {
        return PostAsync<CatalogLabelMatchRequest, CatalogLabelMatchResult>(Base + "/label-matches", request, ct);
    }

    public Task<CatalogDrink> ProposeAsync(CatalogProposeRequest request, CancellationToken ct)
    {
        return PostAsync<CatalogProposeRequest, CatalogDrink>(Base + "/proposals", request, ct);
    }

    public Task<CatalogDrinkPage> ListProposedByAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var query = Query(("userId", userId), ("page", Number(page)), ("pageSize", Number(pageSize)));
        return GetAsync<CatalogDrinkPage>(Base + "/proposals" + query, ct);
    }

    public Task<CatalogDrinkPage> ListPendingAsync(string? origin, int? page, int? pageSize, CancellationToken ct)
    {
        return GetAsync<CatalogDrinkPage>(Base + "/pending" + Query(("origin", origin), ("page", Number(page)), ("pageSize", Number(pageSize))), ct);
    }

    public Task<CatalogLabelImageTaskList> ListPendingLabelImagesAsync(int limit, CancellationToken ct)
    {
        return GetAsync<CatalogLabelImageTaskList>(Base + "/label-images/pending" + Query(("limit", Number(limit))), ct);
    }

    public Task<CatalogLabelImageChange> SetLabelImageAsync(Guid id, CatalogSetLabelImageRequest request, CancellationToken ct)
    {
        return PutAsync<CatalogSetLabelImageRequest, CatalogLabelImageChange>($"{Base}/{id:D}/label-image", request, ct);
    }

    public Task RecordLabelImageFailureAsync(Guid id, CancellationToken ct)
    {
        return PostAsync($"{Base}/{id:D}/label-image/failures", ct);
    }

    public Task<CatalogLabelImageFailures> CountFailedLabelImagesAsync(CancellationToken ct)
    {
        return GetAsync<CatalogLabelImageFailures>(Base + "/label-images/failed", ct);
    }

    public Task<CatalogLabelImageFailures> RequeueFailedLabelImagesAsync(CancellationToken ct)
    {
        return PostContentAsync<CatalogLabelImageFailures>(Base + "/label-images/failed/requeue", new ByteArrayContent([]), ct);
    }

    public Task<CatalogDrink> CorrectAsync(Guid id, CatalogCorrectRequest request, CancellationToken ct)
    {
        return PutAsync<CatalogCorrectRequest, CatalogDrink>($"{Base}/{id:D}", request, ct);
    }

    public Task StopSourceAsync(string source, CancellationToken ct)
    {
        return PostAsync(Sources + Uri.EscapeDataString(source) + "/stop", ct);
    }

    public Task<CatalogSourceImageList> ListSourceImagesAsync(string source, int limit, CancellationToken ct)
    {
        return GetAsync<CatalogSourceImageList>(Sources + Uri.EscapeDataString(source) + "/images" + Query(("limit", Number(limit))), ct);
    }

    public Task ClearSourceImagesAsync(string source, CatalogClearSourceImagesRequest request, CancellationToken ct)
    {
        return PostAsync(Sources + Uri.EscapeDataString(source) + "/images/cleared", request, ct);
    }

    public Task<CatalogSourceRemoval> DeleteUnusedDrinksAsync(string source, CancellationToken ct)
    {
        return DeleteAsync<CatalogSourceRemoval>(Sources + Uri.EscapeDataString(source) + "/drinks", ct);
    }

    public Task<CatalogDrink> ReviewAsync(Guid id, CatalogReviewRequest request, CancellationToken ct)
    {
        return PostAsync<CatalogReviewRequest, CatalogDrink>($"{Base}/{id:D}/review", request, ct);
    }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return GetAsync<JsonElement>("internal/drinks/users/" + Uri.EscapeDataString(userId) + "/export", ct);
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return DeleteAsync(Base + "/users/" + Uri.EscapeDataString(userId) + "/data", ct);
    }

    private static string? Number(int? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>"?a=1&amp;b=2" with the values escaped and the null ones left out; empty without values.</summary>
    private static string Query(params (string Name, string? Value)[] parameters)
    {
        var parts = new List<string>();
        foreach (var (name, value) in parameters)
        {
            if (!string.IsNullOrEmpty(value))
            {
                parts.Add(name + "=" + Uri.EscapeDataString(value));
            }
        }

        return parts.Count == 0 ? string.Empty : "?" + string.Join('&', parts);
    }
}
