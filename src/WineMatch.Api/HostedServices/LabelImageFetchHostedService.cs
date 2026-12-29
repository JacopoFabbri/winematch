using Microsoft.Extensions.Options;
using WineMatch.Api.Options;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.HostedServices;

/// <summary>
/// Copies the label photos of the imported drinks, one batch after another while batches come full, then waits
/// <see cref="LabelImagesOptions.FetchEvery"/>. Starts after the host serves requests; a failed round is logged.
/// </summary>
public sealed partial class LabelImageFetchHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly LabelImagesOptions _options;
    private readonly ILogger<LabelImageFetchHostedService> _logger;

    public LabelImageFetchHostedService(IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, IOptions<LabelImagesOptions> options, ILogger<LabelImageFetchHostedService> logger)
    {
        _scopes = scopes;
        _lifetime = lifetime;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.FetchEvery <= TimeSpan.Zero)
        {
            return;
        }

        await WaitForStartAsync(stoppingToken);
        using var timer = new PeriodicTimer(_options.FetchEvery);
        do
        {
            await RunRoundAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunRoundAsync(CancellationToken stoppingToken)
    {
        try
        {
            int handled;
            do
            {
                await using var scope = _scopes.CreateAsyncScope();
                handled = await scope.ServiceProvider.GetRequiredService<ILabelImageService>().FetchPendingAsync(stoppingToken);
            }
            while (handled >= _options.BatchSize);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            LogRoundFailed(ex);
        }
    }

    private async Task WaitForStartAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource();
        await using var registration = _lifetime.ApplicationStarted.Register(started.SetResult);
        await started.Task.WaitAsync(stoppingToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Label photo round failed")]
    private partial void LogRoundFailed(Exception ex);
}
