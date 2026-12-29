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

    public CatalogDrink Add(DrinkCategory category, string name, string status = CatalogDrink.ApprovedStatus)
    {
        var drink = new CatalogDrink(Guid.NewGuid(), category, name, "Producer", null, "IT", null, null, status);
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
            var items = _drinks.Values.Where(d => d.IsApproved && (text is null || d.Name.Contains(text, StringComparison.OrdinalIgnoreCase))).ToList();
            return Task.FromResult(new CatalogDrinkPage(items, page ?? 1, pageSize ?? 20, items.Count));
        }
    }

    public Task<CatalogDrink> GetAsync(Guid id, CancellationToken ct)
    {
        lock (_drinks)
        {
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
            var items = _drinks.Values.Where(d => d.IsApproved && request.Text.Contains(d.Name, StringComparison.OrdinalIgnoreCase)).Select(d => new CatalogLabelMatch(d, 100)).ToList();
            return Task.FromResult(new CatalogLabelMatchResult(items, 2019, 13.5m));
        }
    }

    public Task<CatalogDrink> ProposeAsync(CatalogProposeRequest request, CancellationToken ct)
    {
        lock (_drinks)
        {
            Proposals.Add(request);
            var drink = new CatalogDrink(request.Id, request.Category, request.Name ?? string.Empty, request.Producer, request.Style, request.Country, request.Region, request.Abv, "Pending");
            _drinks[drink.Id] = drink;
            return Task.FromResult(drink);
        }
    }

    public Task<CatalogDrinkPage> ListProposedByAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return Task.FromResult(new CatalogDrinkPage([], 1, 20, 0));
    }

    public Task<CatalogDrinkPage> ListPendingAsync(int? page, int? pageSize, CancellationToken ct)
    {
        lock (_drinks)
        {
            var items = _drinks.Values.Where(d => !d.IsApproved).ToList();
            return Task.FromResult(new CatalogDrinkPage(items, 1, 20, items.Count));
        }
    }

    public Task<CatalogDrink> ReviewAsync(Guid id, CatalogReviewRequest request, CancellationToken ct)
    {
        lock (_drinks)
        {
            var drink = _drinks[id] with { Status = request.Decision == "Approve" ? "Approved" : "Rejected" };
            _drinks[id] = drink;
            return Task.FromResult(drink);
        }
    }

    public List<string> DeletedUsers { get; } = [];

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        DeletedUsers.Add(userId);
        return Task.CompletedTask;
    }
}
