using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Persistence;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Repositories.INT;
using WineMatch.Social.Tests.Fakes;

namespace WineMatch.Social.Tests;

/// <summary>Real host with the repositories in memory, fake Profiles and Catalog and a recording publisher.</summary>
public sealed class SocialFactory : WebApplicationFactory<Program>
{
    public InMemorySocialStore Store { get; } = new();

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
        builder.UseSetting("DrinkCounts:Enabled", "false");
        builder.UseSetting(DatabaseMigrationExtensions.MigrateOnStartupKey, "false");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IPostRepository>(Store);
            services.AddSingleton<IDrinkCountRepository>(Store);
            services.AddSingleton<IPostLikeRepository>(Store);
            services.AddSingleton<IPostCommentRepository>(Store);
            services.AddSingleton<IProfilesClient>(Profiles);
            services.AddSingleton<ICatalogClient>(Catalog);
            services.AddSingleton<IMessagePublisher>(Publisher);
        });
    }
}
