using System.Text.Json;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Catalog;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>In-memory Catalog that fails with the same codes the real client would throw.</summary>
public sealed class FakeCatalogClient : ICatalogClient
{
    private readonly Dictionary<Guid, CatalogDrink> _drinks = [];

    public List<CatalogProposeRequest> Proposals { get; } = [];

    public List<CatalogSetLabelImageRequest> LabelImages { get; } = [];

    public List<Guid> LabelImageFailures { get; } = [];

    /// <summary>The drink of each image id set.</summary>
    public Dictionary<Guid, Guid> LabelImageDrinks { get; } = [];

    public List<CatalogLabelImageTask> PendingLabelImages { get; } = [];

    public string? LastPendingOrigin { get; private set; }

    public CatalogDrink Add(DrinkCategory category, string name, string status = CatalogDrink.ApprovedStatus, bool? listed = null, string? proposedBy = null)
    {
        var drink = new CatalogDrink(Guid.NewGuid(), category, name, "Producer", null, "IT", null, null, status, listed ?? status == CatalogDrink.ApprovedStatus, ProposedBy: proposedBy);
        lock (_drinks)
        {
            _drinks[drink.Id] = drink;
        }

        return drink;
    }

    public Task<CatalogDrinkPage> SearchAsync(string? text, DrinkCategory? category, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_drinks)
        {
            var items = _drinks.Values.Where(d => d.Listed && (text is null || d.Name.Contains(text, StringComparison.OrdinalIgnoreCase))).ToList();
            return Task.FromResult(new CatalogDrinkPage(items, page ?? 1, pageSize ?? 20, items.Count));
        }
    }

    public Task<CatalogDrink> GetAsync(Guid id, CancellationToken ct)
    {
        lock (_drinks)
        {
            Gets++;
            if (_drinks.TryGetValue(id, out var drink))
            {
                return Task.FromResult(drink);
            }
        }

        throw new WineMatchException(ErrorCodes.DrinkNotFound, "missing", StatusCodes.Status404NotFound);
    }

    public Task<IReadOnlyList<CatalogDrink>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        lock (_drinks)
        {
            IReadOnlyList<CatalogDrink> found = [.. ids.Where(_drinks.ContainsKey).Select(id => _drinks[id])];
            return Task.FromResult(found);
        }
    }

    /// <summary>Every approved drink whose name is in the text, score 100; an empty text is VALIDATION_FAILED.</summary>
    public Task<CatalogLabelMatchResult> MatchLabelAsync(CatalogLabelMatchRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            throw new WineMatchException(ErrorCodes.ValidationFailed, "empty", StatusCodes.Status400BadRequest);
        }

        lock (_drinks)
        {
            var items = _drinks.Values.Where(d => d.Listed && request.Text.Contains(d.Name, StringComparison.OrdinalIgnoreCase)).Select(d => new CatalogLabelMatch(d, 100)).ToList();
            return Task.FromResult(new CatalogLabelMatchResult(items, 2019, 13.5m));
        }
    }

    public Task<CatalogDrink> ProposeAsync(CatalogProposeRequest request, CancellationToken ct)
    {
        lock (_drinks)
        {
            Proposals.Add(request);
            var drink = new CatalogDrink(request.Id, request.Category, request.Name ?? string.Empty, request.Producer, request.Style, request.Country, request.Region, request.Abv, "Pending", ProposedBy: request.UserId);
            _drinks[drink.Id] = drink;
            return Task.FromResult(drink);
        }
    }

    public Task<CatalogDrinkPage> ListProposedByAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return Task.FromResult(new CatalogDrinkPage([], 1, 20, 0));
    }

    public Task<CatalogDrinkPage> ListPendingAsync(string? origin, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_drinks)
        {
            LastPendingOrigin = origin;
            var items = _drinks.Values.Where(d => d.Status == CatalogDrink.PendingStatus).ToList();
            return Task.FromResult(new CatalogDrinkPage(items, 1, 20, items.Count));
        }
    }

    /// <summary>Calls of <see cref="GetAsync"/>: shows what the gateway caches.</summary>
    public int Gets { get; private set; }

    public Task<CatalogDrink> CorrectAsync(Guid id, CatalogCorrectRequest request, CancellationToken ct)
    {
        lock (_drinks)
        {
            var drink = _drinks[id] with { Category = request.Category, Name = request.Name!, Producer = request.Producer, Country = request.Country };
            _drinks[id] = drink;
            return Task.FromResult(drink);
        }
    }

    public List<string> StoppedSources { get; } = [];

    public List<CatalogSourceImage> SourceImages { get; } = [];

    public Task StopSourceAsync(string source, CancellationToken ct)
    {
        StoppedSources.Add(source);
        return Task.CompletedTask;
    }

    public Task<CatalogSourceImageList> ListSourceImagesAsync(string source, int limit, CancellationToken ct)
    {
        return Task.FromResult(new CatalogSourceImageList([.. SourceImages.Take(limit)]));
    }

    public Task ClearSourceImagesAsync(string source, CatalogClearSourceImagesRequest request, CancellationToken ct)
    {
        SourceImages.RemoveAll(i => request.ImageIds.Contains(i.ImageId));
        return Task.CompletedTask;
    }

    public Task<CatalogSourceRemoval> DeleteUnusedDrinksAsync(string source, CancellationToken ct)
    {
        return Task.FromResult(new CatalogSourceRemoval(5, 1));
    }

    public Task<CatalogDrink> ReviewAsync(Guid id, CatalogReviewRequest request, CancellationToken ct)
    {
        lock (_drinks)
        {
            var approved = request.Decision == "Approve";
            var drink = _drinks[id] with { Status = approved ? "Approved" : "Rejected", Listed = approved };
            _drinks[id] = drink;
            return Task.FromResult(drink);
        }
    }

    public Task<CatalogLabelImageTaskList> ListPendingLabelImagesAsync(int limit, CancellationToken ct)
    {
        lock (_drinks)
        {
            return Task.FromResult(new CatalogLabelImageTaskList([.. PendingLabelImages.Take(limit)]));
        }
    }

    public Task<CatalogLabelImageChange> SetLabelImageAsync(Guid id, CatalogSetLabelImageRequest request, CancellationToken ct)
    {
        lock (_drinks)
        {
            if (!_drinks.TryGetValue(id, out var drink))
            {
                throw new WineMatchException(ErrorCodes.DrinkNotFound, "missing", StatusCodes.Status404NotFound);
            }

            LabelImages.Add(request);
            LabelImageDrinks[request.ImageId] = id;
            PendingLabelImages.RemoveAll(t => t.DrinkId == id);
            _drinks[id] = drink with { ImageId = request.ImageId, ImageCredit = request.FromUser ? null : drink.ImageCredit };
            return Task.FromResult(new CatalogLabelImageChange(drink.ImageId));
        }
    }

    public Task RecordLabelImageFailureAsync(Guid id, CancellationToken ct)
    {
        lock (_drinks)
        {
            LabelImageFailures.Add(id);
            PendingLabelImages.RemoveAll(t => t.DrinkId == id);
            return Task.CompletedTask;
        }
    }

    public int FailedLabelImages { get; set; }

    public Task<CatalogLabelImageFailures> CountFailedLabelImagesAsync(CancellationToken ct)
    {
        return Task.FromResult(new CatalogLabelImageFailures(FailedLabelImages));
    }

    public Task<CatalogLabelImageFailures> RequeueFailedLabelImagesAsync(CancellationToken ct)
    {
        var requeued = FailedLabelImages;
        FailedLabelImages = 0;
        return Task.FromResult(new CatalogLabelImageFailures(requeued));
    }

    public void Replace(CatalogDrink drink)
    {
        lock (_drinks)
        {
            _drinks[drink.Id] = drink;
        }
    }

    public List<string> DeletedUsers { get; } = [];

    /// <summary>What the service would export; by default an object naming the user.</summary>
    public JsonElement? Export { get; set; }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(Export ?? JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["userId"] = userId }));
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        DeletedUsers.Add(userId);
        return Task.CompletedTask;
    }
}
