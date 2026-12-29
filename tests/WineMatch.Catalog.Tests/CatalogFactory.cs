using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.Tests.Fakes;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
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
        builder.UseSetting("ConnectionStrings:" + ResourceNames.RabbitMq, "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Aspire:RabbitMQ:Client:DisableHealthChecks", "true");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IDrinkRepository>(Drinks);
            foreach (var consumer in services.Where(IsConsumer).ToList())
            {
                services.Remove(consumer);
            }
        });
    }

    /// <summary>Every consumer, whatever its message: without a broker it would stop the host from starting.</summary>
    private static bool IsConsumer(ServiceDescriptor descriptor)
    {
        var type = descriptor.ImplementationType;
        while (type is not null)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(MessageConsumer<>))
            {
                return true;
            }

            type = type.BaseType;
        }

        return false;
    }
}
