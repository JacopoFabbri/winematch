namespace WineMatch.Catalog.Options;

public sealed class CatalogOptions
{
    public const string SectionName = "Catalog";

    /// <summary>Insert the drinks of Seed/drinks.json that are missing. Idempotent: existing rows are never changed.</summary>
    public bool SeedOnStartup { get; set; } = true;
}
