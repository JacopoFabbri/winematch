using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>When each source was imported last: a source runs again only after the configured interval.</summary>
public interface IImportRunSubService
{
    /// <summary>
    /// Never imported, last run older than the interval, or a run that failed or stopped half way and is older than
    /// the retry pause.
    /// </summary>
    Task<bool> IsDueAsync(DrinkSource source, DateTimeOffset now, CancellationToken ct);

    Task<ImportRun> StartAsync(DrinkSource source, DateTimeOffset now, CancellationToken ct);

    Task FinishAsync(ImportRun run, ImportResult result, DateTimeOffset now, CancellationToken ct);

    Task FailAsync(ImportRun run, string errorCode, DateTimeOffset now, CancellationToken ct);

    /// <summary>The stable code of an import that failed, for the run and the log.</summary>
    string ErrorCodeOf(Exception ex);
}
