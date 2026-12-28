using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.Notifications.Tests.Fakes;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Notifications.Tests;

/// <summary>Real host with the repositories in memory and fake Profiles, push services, SMTP and broker.</summary>
public sealed class NotificationsFactory : WebApplicationFactory<Program>
{
    public InMemoryNotificationStore Store { get; } = new();

    public FakeProfilesClient Profiles { get; } = new();

    public FakeWebPushClient Push { get; } = new();

    public FakeEmailClient Email { get; } = new();

    public RecordingMessagePublisher Publisher { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.Database, "Host=localhost;Database=test;Username=test;Password=test");
        builder.UseSetting("Aspire:Npgsql:EntityFrameworkCore:PostgreSQL:DisableHealthChecks", "true");
        builder.UseSetting("ConnectionStrings:" + ResourceNames.RabbitMq, "amqp://guest:guest@localhost:5672");
        builder.UseSetting("Aspire:RabbitMQ:Client:DisableHealthChecks", "true");
        builder.UseSetting(DatabaseMigrationExtensions.MigrateOnStartupKey, "false");
        builder.UseSetting("Notifications:SiteUrl", "https://winematch.test");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<INotificationRepository>(Store);
            services.AddSingleton<IPreferenceRepository>(Store);
            services.AddSingleton<IPushSubscriptionRepository>(Store);
            services.AddSingleton<IVapidKeyRepository>(Store);
            services.AddSingleton<IProfilesClient>(Profiles);
            services.AddSingleton<IWebPushClient>(Push);
            services.AddSingleton<IEmailClient>(Email);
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
