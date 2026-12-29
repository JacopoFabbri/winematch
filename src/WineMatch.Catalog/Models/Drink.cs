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
    public const int ExternalIdMaxLength = 64;
    public const int DedupKeyMaxLength = 250;
    public const int ImageUrlMaxLength = 1000;
    public const int ImageCreditMaxLength = 200;
    public const int ImageLicenseMaxLength = 60;
    public const int ImagePageMaxLength = 500;

    /// <summary>Downloads of a label photo before it is given up (<see cref="LabelImageState.Failed"/>).</summary>
    public const int MaxImageAttempts = 3;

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

    /// <summary>Name and producer normalized: an import skips a drink whose key is already in its category.</summary>
    public required string DedupKey { get; init; }

    /// <summary>Id in the source of an imported drink ("off:&lt;barcode&gt;", "wd:&lt;Q-id&gt;"); null otherwise.</summary>
    public string? ExternalId { get; init; }

    /// <summary>
    /// Name the source gave, kept when an admin corrects it: the corrections are the examples to improve the clean-up
    /// of the imported names. Null when the name was never corrected.
    /// </summary>
    public string? ImportedName { get; init; }

    public LabelImageState ImageState { get; init; }

    /// <summary>Id of the stored files (the gateway builds the keys); a new photo gets a new id.</summary>
    public Guid? ImageId { get; init; }

    /// <summary>Where the gateway downloads the photo of an imported drink.</summary>
    public string? ImageSourceUrl { get; init; }

    public int ImageAttempts { get; init; }

    /// <summary>Author of the photo, shown with it as the licence asks; null for a photo of a user.</summary>
    public string? ImageCredit { get; init; }

    public string? ImageLicense { get; init; }

    /// <summary>Page of the photo or of the product at the source, linked from the credit.</summary>
    public string? ImagePage { get; init; }

    /// <summary>Taste cards with this drink, as Profiles last counted them (<see cref="CardCountAt"/>).</summary>
    public int CardCount { get; init; }

    public DateTimeOffset? CardCountAt { get; init; }

    /// <summary>Tasting posts about this drink, as Social last counted them (<see cref="PostCountAt"/>).</summary>
    public int PostCount { get; init; }

    public DateTimeOffset? PostCountAt { get; init; }

    /// <summary>
    /// <see cref="CardCount"/> + <see cref="PostCount"/>, kept in a column so the catalog sorts by it (decided with the
    /// product owner: WineMatch's own use first, then <see cref="ExternalPopularity"/>, then the name).
    /// </summary>
    public int Popularity { get; init; }

    /// <summary>
    /// How known the drink is at its open source: people who scanned it on Open Food Facts, or Wikipedia pages about
    /// it on Wikidata (sitelinks). Two different scales, only used to break the ties of <see cref="Popularity"/>.
    /// </summary>
    public int? ExternalPopularity { get; init; }

    /// <summary>
    /// Searchable and usable in cards and posts: approved, or imported and complete (name, producer and a stored
    /// photo) while it waits for the review. A drink proposed by a user is listed only once approved.
    /// </summary>
    public bool IsListed
    {
        get
        {
            return Status == DrinkStatus.Approved
                || (Status == DrinkStatus.Pending && IsImported(Source) && Producer is not null && ImageState == LabelImageState.Stored);
        }
    }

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
            DedupKey = DedupKeyOf(seed.Name, seed.Producer),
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
            DedupKey = DedupKeyOf(draft.Name, draft.Producer),
        };
    }

    /// <summary>Pending, with the photo still to download when the source has one.</summary>
    public static Drink Imported(Guid id, ImportCandidate candidate, DateTimeOffset now)
    {
        return new()
        {
            Id = id,
            Category = candidate.Category,
            Name = candidate.Name,
            Producer = candidate.Producer,
            Country = candidate.Country,
            Status = DrinkStatus.Pending,
            Source = candidate.Source,
            CreatedAt = now,
            SearchText = Models.SearchText.From(candidate.Name, candidate.Producer).Value,
            DedupKey = candidate.DedupKey,
            ExternalId = candidate.ExternalId,
            ImageState = candidate.ImageUrl is null ? LabelImageState.None : LabelImageState.Pending,
            ImageSourceUrl = candidate.ImageUrl,
            ImageCredit = candidate.ImageCredit,
            ImageLicense = candidate.ImageLicense,
            ImagePage = candidate.ImagePage,
            ExternalPopularity = candidate.Popularity,
        };
    }

    /// <summary>The same drink with the fields an admin corrected, and the texts of search and dedup that follow them.</summary>
    public Drink Corrected(DrinkDraft draft)
    {
        var renamed = IsImported(Source) && !string.Equals(Name, draft.Name, StringComparison.Ordinal);
        return this with
        {
            Category = draft.Category,
            Name = draft.Name,
            Producer = draft.Producer,
            Country = draft.Country,
            SearchText = Models.SearchText.From(draft.Name, draft.Producer, draft.Style).Value,
            DedupKey = DedupKeyOf(draft.Name, draft.Producer),
            ImportedName = renamed ? ImportedName ?? Name : ImportedName,
        };
    }

    public static string DedupKeyOf(string name, string? producer)
    {
        var key = Models.SearchText.From(name, producer).Value;
        return key.Length <= DedupKeyMaxLength ? key : key[..DedupKeyMaxLength];
    }

    public static bool IsImported(DrinkSource source)
    {
        return source is DrinkSource.OpenFoodFacts or DrinkSource.Wikidata;
    }

    public DrinkView ToView()
    {
        return new(Id, Category, Name, Producer, Style, Country, Region, Abv, Status, IsListed, Source, ProposedBy, ImageState == LabelImageState.Stored ? ImageId : null, ImageCredit, ImageLicense, ImagePage);
    }
}
