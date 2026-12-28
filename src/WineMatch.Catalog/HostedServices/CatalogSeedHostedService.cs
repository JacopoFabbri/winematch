using Microsoft.Extensions.Options;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.Services.INT;

namespace WineMatch.Catalog.HostedServices;

/// <summary>
/// Loads the curated drinks before the service answers, so the test accounts' cards (seeded by Profiles) always
/// find them. Runs after the migrations, which <c>Program</c> applies before starting the host.
/// </summary>
public sealed partial class CatalogSeedHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IOptions<CatalogOptions> _options;
    private readonly ILogger<CatalogSeedHostedService> _logger;

    public CatalogSeedHostedService(IServiceScopeFactory scopes, IOptions<CatalogOptions> options, ILogger<CatalogSeedHostedService> logger)
    {
        _scopes = scopes;
        _options = options;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.Value.SeedOnStartup)
        {
            return;
        }

        await using var scope = _scopes.CreateAsyncScope();
        var inserted = await scope.ServiceProvider.GetRequiredService<ICatalogSeedService>().SeedAsync(cancellationToken);
        LogSeeded(inserted);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Catalog seed: {Inserted} drinks inserted")]
    private partial void LogSeeded(int inserted);
}
