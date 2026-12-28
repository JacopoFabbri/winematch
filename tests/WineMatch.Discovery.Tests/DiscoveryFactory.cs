using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using WineMatch.Discovery.Clients.INT;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.Discovery.Tests.Fakes;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Discovery.Tests;

/// <summary>Real host with in-memory state and fake Profiles and Catalog: no database, no broker, no periodic sync.</summary>
public sealed class DiscoveryFactory : WebApplicationFactory<Program>
{
    public DiscoveryFactory()
    {
        Candidates = new InMemoryCandidateRepository(State);
    }

    public InMemoryPoolStateRepository State { get; } = new();

    public InMemoryCandidateRepository Candidates { get; }

    public InMemoryLikeRepository Likes { get; } = new();

    public FakeProfilesClient Profiles { get; } = new();

    public FakeCatalogClient Catalog { get; } = new();

    public RecordingMessagePublisher Publisher { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.Database, "Host=localhost;Database=test;Username=test;Password=test");
        builder.UseSetting("Aspire:Npgsql:EntityFrameworkCore:PostgreSQL:DisableHealthChecks", "true");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.RabbitMq, "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Aspire:RabbitMQ:Client:DisableHealthChecks", "true");
        builder.UseSetting(DatabaseMigrationExtensions.MigrateOnStartupKey, "false");
        builder.UseSetting("Discovery:SyncInterval", "00:00:00");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ICandidateRepository>(Candidates);
            services.AddSingleton<IPoolStateRepository>(State);
            services.AddSingleton<ILikeRepository>(Likes);
            services.AddSingleton<IProfilesClient>(Profiles);
            services.AddSingleton<ICatalogClient>(Catalog);
            services.AddSingleton<IMessagePublisher>(Publisher);
            foreach (var consumer in services.Where(IsConsumer).ToList())
            {
                services.Remove(consumer);
            }
        });
    }

    /// <summary>Every consumer, also the ones added later: without a broker they would stop the host.</summary>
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
