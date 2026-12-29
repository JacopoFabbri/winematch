using System.Text.Json;
using Microsoft.Extensions.Options;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class ImportRunSubService : IImportRunSubService
{
    private readonly IDrinkRepository _drinks;
    private readonly CatalogImportOptions _options;

    public ImportRunSubService(IDrinkRepository drinks, IOptions<CatalogImportOptions> options)
    {
        _drinks = drinks;
        _options = options.Value;
    }

    public async Task<bool> IsDueAsync(DrinkSource source, DateTimeOffset now, CancellationToken ct)
    {
        var run = await _drinks.GetImportRunAsync(source, ct);
        if (run is null)
        {
            return true;
        }

        if (run.StoppedAt is not null)
        {
            return false;
        }

        var complete = run.FinishedAt is not null && run.ErrorCode is null;
        var since = run.FinishedAt ?? run.StartedAt;
        return now - since >= (complete ? _options.Interval : _options.RetryAfter);
    }

    public async Task<ImportRun> StartAsync(DrinkSource source, DateTimeOffset now, CancellationToken ct)
    {
        var run = ImportRun.Started(source, now);
        await _drinks.SaveImportRunAsync(run, ct);
        return run;
    }

    public Task FinishAsync(ImportRun run, ImportResult result, DateTimeOffset now, CancellationToken ct)
    {
        return _drinks.SaveImportRunAsync(run.Finished(result, now), ct);
    }

    public Task FailAsync(ImportRun run, string errorCode, DateTimeOffset now, CancellationToken ct)
    {
        return _drinks.SaveImportRunAsync(run.Failed(errorCode, now), ct);
    }

    public string ErrorCodeOf(Exception ex)
    {
        return ex switch
        {
            HttpRequestException or TaskCanceledException => ErrorCodes.ImportSourceUnavailable,
            JsonException or InvalidDataException => ErrorCodes.ImportSourceInvalid,
            _ => ErrorCodes.ImportFailed,
        };
    }
}
