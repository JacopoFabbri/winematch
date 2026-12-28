using Microsoft.Extensions.Options;
using WineMatch.Discovery.Options;
using WineMatch.Discovery.Services.INT;

namespace WineMatch.Discovery.HostedServices;

/// <summary>
/// At startup and then every <see cref="DiscoveryOptions.SyncInterval"/>, reads the profiles changed since the
/// cursor: the changes whose event was lost, and the profiles created before Discovery existed. A failed round is
/// logged and the next one retries from the same cursor.
/// </summary>
public sealed partial class CandidateSyncHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<DiscoveryOptions> _options;
    private readonly ILogger<CandidateSyncHostedService> _logger;

    public CandidateSyncHostedService(IServiceScopeFactory scopeFactory, IOptions<DiscoveryOptions> options, ILogger<CandidateSyncHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = _options.Value.SyncInterval;
        if (interval <= TimeSpan.Zero)
        {
            return;
        }

        using var timer = new PeriodicTimer(interval);
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var read = await scope.ServiceProvider.GetRequiredService<ICandidateSyncService>().SyncChangesAsync(stoppingToken);
            if (read > 0)
            {
                LogSynced(read);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown.
        }
        catch (Exception ex)
        {
            LogSyncFailed(ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Discovery sync: {Read} profiles read")]
    private partial void LogSynced(int read);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Discovery sync failed; the next round retries from the same cursor")]
    private partial void LogSyncFailed(Exception exception);
}
