using System.Text.Json;
using System.Text.Json.Serialization;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class CatalogSeedSubService : ICatalogSeedSubService
{
    internal const string ResourceName = "WineMatch.Catalog.Seed.drinks.json";

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private readonly IDrinkRepository _drinks;

    public CatalogSeedSubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public async Task<int> SeedAsync(DateTimeOffset now, CancellationToken ct)
    {
        var seed = await ReadAsync(ct);
        var drinks = seed.Select(s => Drink.FromSeed(s, now)).ToList();
        return await _drinks.AddMissingAsync(drinks, ct);
    }

    public async Task<int> BackfillDedupKeysAsync(CancellationToken ct)
    {
        var drinks = await _drinks.ListWithoutDedupKeyAsync(ct);
        foreach (var drink in drinks)
        {
            await _drinks.SetDedupKeyAsync(drink.Id, Drink.DedupKeyOf(drink.Name, drink.Producer), ct);
        }

        return drinks.Count;
    }

    internal static async Task<IReadOnlyList<SeedDrink>> ReadAsync(CancellationToken ct)
    {
        await using var stream = typeof(CatalogSeedSubService).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        var drinks = await JsonSerializer.DeserializeAsync<List<SeedDrink>>(stream, JsonOptions, ct);
        return drinks ?? throw new InvalidDataException("The drinks seed is empty.");
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
