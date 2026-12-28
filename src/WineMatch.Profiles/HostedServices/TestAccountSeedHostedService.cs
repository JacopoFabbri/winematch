using Microsoft.Extensions.Options;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Options;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.HostedServices;

/// <summary>
/// Development: the realm imported by the AppHost has fixed ids for Prova and Prova2, so their data is loaded at
/// every start (idempotent). Production leaves the options empty and the admin loads them once.
/// </summary>
public sealed partial class TestAccountSeedHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IOptions<TestAccountsOptions> _options;
    private readonly ILogger<TestAccountSeedHostedService> _logger;

    public TestAccountSeedHostedService(IServiceScopeFactory scopes, IOptions<TestAccountsOptions> options, ILogger<TestAccountSeedHostedService> logger)
    {
        _scopes = scopes;
        _options = options;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (string.IsNullOrWhiteSpace(options.ProvaUserId) || string.IsNullOrWhiteSpace(options.Prova2UserId))
        {
            return;
        }

        await using var scope = _scopes.CreateAsyncScope();
        var request = new TestAccountsRequest(options.ProvaUserId, options.Prova2UserId);
        var result = await scope.ServiceProvider.GetRequiredService<IProfileService>().SeedTestAccountsAsync(request, cancellationToken);
        LogSeeded(result.Profiles, result.Entries, result.Vintages);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Test accounts seed: {Profiles} profiles, {Entries} entries, {Vintages} vintages inserted")]
    private partial void LogSeeded(int profiles, int entries, int vintages);
}
