using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using WineMatch.Profiles.Clients.INT;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.Tests.Fakes;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Profiles.Tests;

/// <summary>Real host with in-memory profiles and cards and a fake Catalog: no database, no test accounts at startup.</summary>
public sealed class ProfilesFactory : WebApplicationFactory<Program>
{
    public InMemoryProfileRepository Profiles { get; } = new();

    public InMemoryTasteCardRepository Card { get; } = new();

    public FakeCatalogClient Catalog { get; } = new();

    public InMemoryProfilePhotoRepository Photos { get; } = new();

    public RecordingMessagePublisher Publisher { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.Database, "Host=localhost;Database=test;Username=test;Password=test");
        builder.UseSetting("Aspire:Npgsql:EntityFrameworkCore:PostgreSQL:DisableHealthChecks", "true");
        builder.UseSetting(DatabaseMigrationExtensions.MigrateOnStartupKey, "false");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.RabbitMq, "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Aspire:RabbitMQ:Client:DisableHealthChecks", "true");
        builder.UseSetting("DrinkCounts:Enabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IProfileRepository>(Profiles);
            services.AddSingleton<ITasteCardRepository>(Card);
            services.AddSingleton<IDrinkCountRepository>(Card);
            services.AddSingleton<IFollowRepository>(new InMemoryFollowRepository(Profiles));
            services.AddSingleton<IBlockRepository>(new InMemoryBlockRepository(Profiles));
            services.AddSingleton<IReportRepository>(new InMemoryReportRepository());
            services.AddSingleton<IProfilePhotoRepository>(Photos);
            services.AddSingleton<IAgeDeclarationRepository>(new InMemoryAgeDeclarationRepository());
            services.AddSingleton<ISuspensionRepository>(new InMemorySuspensionRepository());
            services.AddSingleton<ICatalogClient>(Catalog);
            services.AddSingleton<IMessagePublisher>(Publisher);
        });
    }
}
