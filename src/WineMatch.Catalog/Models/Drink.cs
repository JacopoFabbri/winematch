using WineMatch.ServiceDefaults.Models;
namespace WineMatch.Catalog.Models;

/// <summary>A wine, beer or amaro of the catalog. Vintages are not part of the drink: they belong to a taste card.</summary>
public sealed record Drink
{
    public const int NameMaxLength = 120;
    public const int ProducerMaxLength = 120;
    public const int StyleMaxLength = 80;
    public const int RegionMaxLength = 80;
    public const int CountryLength = 2;
    public const int UserIdMaxLength = 64;
    public const int SearchTextMaxLength = 400;

    public required Guid Id { get; init; }

    public required DrinkCategory Category { get; init; }

    public required string Name { get; init; }

    public string? Producer { get; init; }

    /// <summary>Denomination or style: "Barolo DOCG", "IPA", "Amaro alpino".</summary>
    public string? Style { get; init; }

    /// <summary>ISO 3166-1 alpha-2, uppercase.</summary>
    public string? Country { get; init; }

    public string? Region { get; init; }

    /// <summary>Alcohol by volume, percent. Left empty when it changes between vintages or batches.</summary>
    public decimal? Abv { get; init; }

    public required DrinkStatus Status { get; init; }

    public required DrinkSource Source { get; init; }

    /// <summary>Keycloak <c>sub</c> of the user who proposed it; null for the seed.</summary>
    public string? ProposedBy { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ReviewedAt { get; init; }

    /// <summary>Name, producer and style as <see cref="Models.SearchText"/>: the column of the trigram index.</summary>
    public required string SearchText { get; init; }

    public static Drink FromSeed(SeedDrink seed, DateTimeOffset now)
    {
        return new()
        {
            Id = seed.Id,
            Category = seed.Category,
            Name = seed.Name,
            Producer = seed.Producer,
            Style = seed.Style,
            Country = seed.Country,
            Region = seed.Region,
            Abv = seed.Abv,
            Status = DrinkStatus.Approved,
            Source = DrinkSource.Seed,
            CreatedAt = now,
            SearchText = Models.SearchText.From(seed.Name, seed.Producer, seed.Style).Value,
        };
    }

    public static Drink Proposed(Guid id, DrinkDraft draft, string userId, DateTimeOffset now)
    {
        return new()
        {
            Id = id,
            Category = draft.Category,
            Name = draft.Name,
            Producer = draft.Producer,
            Style = draft.Style,
            Country = draft.Country,
            Region = draft.Region,
            Abv = draft.Abv,
            Status = DrinkStatus.Pending,
            Source = DrinkSource.User,
            ProposedBy = userId,
            CreatedAt = now,
            SearchText = Models.SearchText.From(draft.Name, draft.Producer, draft.Style).Value,
        };
    }

    public DrinkView ToView()
    {
        return new(Id, Category, Name, Producer, Style, Country, Region, Abv, Status);
    }
}
