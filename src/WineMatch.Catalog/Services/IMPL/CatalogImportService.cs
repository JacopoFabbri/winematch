using WineMatch.Catalog.Models;
using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.Services.IMPL;

public sealed partial class CatalogImportService : ICatalogImportService
{
    private static readonly DrinkSource[] Sources = [DrinkSource.OpenFoodFacts, DrinkSource.Wikidata];

    private readonly IImportRunSubService _runs;
    private readonly IOffImportSubService _openFoodFacts;
    private readonly IWikidataImportSubService _wikidata;
    private readonly IImportStoreSubService _store;
    private readonly TimeProvider _time;
    private readonly ILogger<CatalogImportService> _logger;

    public CatalogImportService(
        IImportRunSubService runs,
        IOffImportSubService openFoodFacts,
        IWikidataImportSubService wikidata,
        IImportStoreSubService store,
        TimeProvider time,
        ILogger<CatalogImportService> logger)
    {
        _runs = runs;
        _openFoodFacts = openFoodFacts;
        _wikidata = wikidata;
        _store = store;
        _time = time;
        _logger = logger;
    }

    public async Task RunDueAsync(CancellationToken ct)
    {
        foreach (var source in Sources)
        {
            if (!await _runs.IsDueAsync(source, _time.GetUtcNow(), ct))
            {
                continue;
            }

            var run = await _runs.StartAsync(source, _time.GetUtcNow(), ct);
            LogStarted(source);
            try
            {
                var candidates = source == DrinkSource.OpenFoodFacts
                    ? await _openFoodFacts.FetchAsync(ct)
                    : await _wikidata.FetchAsync(ct);
                var inserted = await _store.SaveAsync(candidates, _time.GetUtcNow(), ct);
                await _runs.FinishAsync(run, new ImportResult(candidates.Count, inserted), _time.GetUtcNow(), ct);
                LogFinished(source, candidates.Count, inserted);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                var code = _runs.ErrorCodeOf(ex);
                await _runs.FailAsync(run, code, _time.GetUtcNow(), CancellationToken.None);
                LogFailed(ex, source, code);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Import of {Source} started")]
    private partial void LogStarted(DrinkSource source);

    [LoggerMessage(Level = LogLevel.Information, Message = "Import of {Source} finished: {Seen} candidates, {Inserted} new drinks")]
    private partial void LogFinished(DrinkSource source, int seen, int inserted);

    [LoggerMessage(Level = LogLevel.Error, Message = "Import of {Source} failed with {ErrorCode}")]
    private partial void LogFailed(Exception ex, DrinkSource source, string errorCode);
}
