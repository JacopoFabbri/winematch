using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WineMatch.ServiceDefaults.Persistence;

public static class DatabaseMigrationExtensions
{
    /// <summary>Set to <c>false</c> in tests, where the database is replaced by in-memory repositories.</summary>
    public const string MigrateOnStartupKey = "Database:MigrateOnStartup";

    /// <summary>
    /// A migration that fills a new table from an existing one runs longer than a query (default 30 s), but still ends
    /// before a Kubernetes startup probe of a few minutes gives up on the pod.
    /// </summary>
    private static readonly TimeSpan MigrationTimeout = TimeSpan.FromMinutes(4);

    /// <summary>
    /// Applies pending migrations before the service starts answering. EF Core locks the database while
    /// migrating, so several replicas starting together do not run the same migration twice.
    /// </summary>
    public static async Task MigrateDatabaseAsync<TContext>(this WebApplication app, CancellationToken ct = default)
        where TContext : DbContext
    {
        if (!app.Configuration.GetValue(MigrateOnStartupKey, defaultValue: true))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<TContext>().Database;
        database.SetCommandTimeout(MigrationTimeout);
        await database.MigrateAsync(ct);
    }
}
