using Microsoft.Extensions.Options;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.Services.INT;

namespace WineMatch.Catalog.HostedServices;

/// <summary>
/// Checks every <see cref="CatalogImportOptions.CheckEvery"/> whether a source is due and imports it. Starts after the
/// host serves requests; a failed round is logged and the next one runs as usual.
/// </summary>
public sealed partial class CatalogImportScheduler : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly CatalogImportOptions _options;
    private readonly ILogger<CatalogImportScheduler> _logger;

    public CatalogImportScheduler(IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, IOptions<CatalogImportOptions> options, ILogger<CatalogImportScheduler> logger)
    {
        _scopes = scopes;
        _lifetime = lifetime;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        await WaitForStartAsync(stoppingToken);
        using var timer = new PeriodicTimer(_options.CheckEvery);
        do
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ICatalogImportService>().RunDueAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                LogRoundFailed(ex);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task WaitForStartAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource();
        await using var registration = _lifetime.ApplicationStarted.Register(started.SetResult);
        await started.Task.WaitAsync(stoppingToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Catalog import round failed")]
    private partial void LogRoundFailed(Exception ex);
}
