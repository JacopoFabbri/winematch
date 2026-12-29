namespace WineMatch.Catalog.Services.INT;

/// <summary>The import of the open sources (Open Food Facts, Wikidata), run by the scheduler.</summary>
public interface ICatalogImportService
{
    /// <summary>Imports each source whose last run is old enough; a failing source does not stop the other.</summary>
    Task RunDueAsync(CancellationToken ct);
}
