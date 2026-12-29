using Microsoft.Extensions.Options;
using WineMatch.Api.Options;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.HostedServices;

/// <summary>
/// Development: loads the photos and posts of Prova and Prova2 once the gateway is up. Profiles seeds their profiles
/// at its own start, which may still be running: the seed is retried a few times before giving up (only logged).
/// </summary>
public sealed partial class TestAccountSocialSeedHostedService : BackgroundService
{
    private const int Attempts = 10;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopes;
    private readonly IOptions<TestAccountsOptions> _options;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<TestAccountSocialSeedHostedService> _logger;

    public TestAccountSocialSeedHostedService(IServiceScopeFactory scopes, IOptions<TestAccountsOptions> options, IHostApplicationLifetime lifetime, ILogger<TestAccountSocialSeedHostedService> logger)
    {
        _scopes = scopes;
        _options = options;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = _options.Value;
        if (string.IsNullOrWhiteSpace(options.ProvaUserId) || string.IsNullOrWhiteSpace(options.Prova2UserId))
        {
            return;
        }

        await WaitForStartAsync(stoppingToken);
        for (var attempt = 1; attempt <= Attempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                var seed = scope.ServiceProvider.GetRequiredService<ITestAccountSocialSeedSubService>();
                var result = await seed.SeedAsync(options.ProvaUserId, options.Prova2UserId, stoppingToken);
                var events = await scope.ServiceProvider.GetRequiredService<ITestAccountEventSeedSubService>().SeedAsync(options.ProvaUserId, options.Prova2UserId, stoppingToken);
                LogSeeded(result.Photos, result.Posts, events.Events, events.Moved);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogRetry(ex, attempt);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private Task WaitForStartAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource();
        _lifetime.ApplicationStarted.Register(started.SetResult);
        return started.Task.WaitAsync(stoppingToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Test accounts social seed: {Photos} photos, {Posts} posts, {Events} events inserted, {Moved} past events moved ahead")]
    private partial void LogSeeded(int photos, int posts, int events, int moved);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Test accounts social seed failed (attempt {Attempt}); retrying")]
    private partial void LogRetry(Exception exception, int attempt);
}
