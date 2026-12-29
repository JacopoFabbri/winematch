using Microsoft.Extensions.Options;
using WineMatch.Social.Options;
using WineMatch.Social.Services.INT;

namespace WineMatch.Social.HostedServices;

/// <summary>
/// Publishes the post count of every drink once the host serves requests, then every
/// <see cref="DrinkCountOptions.Every"/>: fills the counts made before the catalog sorted by popularity and corrects
/// the messages lost on the way. A failed round is logged and the next one runs as usual.
/// </summary>
public sealed partial class DrinkCountScheduler : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly DrinkCountOptions _options;
    private readonly ILogger<DrinkCountScheduler> _logger;

    public DrinkCountScheduler(IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, IOptions<DrinkCountOptions> options, ILogger<DrinkCountScheduler> logger)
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
        using var timer = new PeriodicTimer(_options.Every);
        do
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                var drinks = await scope.ServiceProvider.GetRequiredService<IDrinkCountService>().PublishAllAsync(stoppingToken);
                LogRoundDone(drinks);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Drink post counts published for {Drinks} drinks")]
    private partial void LogRoundDone(int drinks);

    [LoggerMessage(Level = LogLevel.Error, Message = "Drink post count round failed")]
    private partial void LogRoundFailed(Exception ex);
}
