using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.Tests.Fakes;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Catalog.Tests;

/// <summary>Real host with an in-memory catalog: no database, no migrations, no seed at startup.</summary>
public sealed class CatalogFactory : WebApplicationFactory<Program>
{
    public InMemoryDrinkRepository Drinks { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.Database, "Host=localhost;Database=test;Username=test;Password=test");
        builder.UseSetting("Aspire:Npgsql:EntityFrameworkCore:PostgreSQL:DisableHealthChecks", "true");
        builder.UseSetting(DatabaseMigrationExtensions.MigrateOnStartupKey, "false");
        builder.UseSetting("Catalog:SeedOnStartup", "false");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IDrinkRepository>(Drinks);
        });
    }
}
