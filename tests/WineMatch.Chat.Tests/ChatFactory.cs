using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using WineMatch.Chat.Clients.INT;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.Tests.Fakes;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Chat.Tests;

/// <summary>Real host with the repositories in memory, fake Profiles and a recording publisher; no expiry job.</summary>
public sealed class ChatFactory : WebApplicationFactory<Program>
{
    public InMemoryChatStore Store { get; } = new();

    public InMemoryConversationEventStore Events { get; } = new();

    public FakeProfilesClient Profiles { get; } = new();

    public RecordingMessagePublisher Publisher { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.Database, "Host=localhost;Database=test;Username=test;Password=test");
        builder.UseSetting("Aspire:Npgsql:EntityFrameworkCore:PostgreSQL:DisableHealthChecks", "true");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.RabbitMq, "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Aspire:RabbitMQ:Client:DisableHealthChecks", "true");
        builder.UseSetting(DatabaseMigrationExtensions.MigrateOnStartupKey, "false");
        builder.UseSetting("Chat:ExpiryInterval", "00:00:00");
        builder.UseSetting("Chat:MaxDevicesPerUser", "3");
        builder.UseSetting("Chat:MaxEventParticipants", "4");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IDeviceRepository>(Store);
            services.AddSingleton<IKeyPackageRepository>(Store);
            services.AddSingleton<IConversationRepository>(Store);
            services.AddSingleton<IEventChatRepository>(Store);
            services.AddSingleton<IMessageRepository>(Store);
            services.AddSingleton<IChatFileRepository>(Store);
            services.AddSingleton<IConversationEventRepository>(Events);
            services.AddSingleton<IChatPreferenceRepository>(new InMemoryChatPreferenceRepository());
            services.AddSingleton<IProfilesClient>(Profiles);
            services.AddSingleton<IMessagePublisher>(Publisher);
        });
    }
}
