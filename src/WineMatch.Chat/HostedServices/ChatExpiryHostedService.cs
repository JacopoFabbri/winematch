using Microsoft.Extensions.Options;
using WineMatch.Chat.Options;
using WineMatch.Chat.Services.INT;

namespace WineMatch.Chat.HostedServices;

/// <summary>
/// Every <see cref="ChatOptions.ExpiryInterval"/>, deletes the temporary chats whose 30 days are over. A failed
/// round is logged and the next one retries. The chats are also hidden as soon as they expire, so a late round
/// only delays the cleanup.
/// </summary>
public sealed partial class ChatExpiryHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<ChatOptions> _options;
    private readonly ILogger<ChatExpiryHostedService> _logger;

    public ChatExpiryHostedService(IServiceScopeFactory scopeFactory, IOptions<ChatOptions> options, ILogger<ChatExpiryHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = _options.Value.ExpiryInterval;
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
            var deleted = await scope.ServiceProvider.GetRequiredService<IChatMaintenanceService>().DeleteExpiredAsync(stoppingToken);
            if (deleted > 0)
            {
                LogDeleted(deleted);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown.
        }
        catch (Exception ex)
        {
            LogFailed(ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Chat expiry: {Deleted} temporary chats deleted")]
    private partial void LogDeleted(int deleted);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Chat expiry failed; the next round retries")]
    private partial void LogFailed(Exception exception);
}
