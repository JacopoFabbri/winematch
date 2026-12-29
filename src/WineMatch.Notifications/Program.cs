using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WineMatch.Notifications.Clients.IMPL;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Consumers;
using WineMatch.Notifications.Options;
using WineMatch.Notifications.Repositories;
using WineMatch.Notifications.Repositories.IMPL;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.Notifications.Services.IMPL;
using WineMatch.Notifications.Services.INT;
using WineMatch.Notifications.SubServices.IMPL;
using WineMatch.Notifications.SubServices.INT;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Shared bootstrap: telemetry, health checks, service discovery, ProblemDetails with error codes.
builder.AddServiceDefaults();

// Internal API only: the browser never reaches this service, the gateway does.
builder.Services.AddControllers();

// Options: the SMTP server is optional (no server, no emails), so a missing one does not stop the start.
builder.Services.AddOptions<NotificationsOptions>()
    .BindConfiguration(NotificationsOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<EmailOptions>()
    .BindConfiguration(EmailOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<ServicesOptions>()
    .BindConfiguration(ServicesOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Infrastructure: schema "notifications" of the application database.
builder.AddNpgsqlDbContext<NotificationsDbContext>(ResourceNames.Database, configureDbContextOptions: ConfigureDbContext);
builder.Services.AddSingleton(TimeProvider.System);

// Clients: Profiles gives the name of who caused a notification; the push services keep the standard retries
// (a repeated push shows once: the service worker tags it by its link); SMTP is not HTTP.
builder.Services.AddHttpClient<IProfilesClient, ProfilesClient>(ConfigureProfilesClient);
builder.Services.AddHttpClient<IWebPushClient, WebPushClient>();
builder.Services.AddSingleton<IEmailClient, SmtpEmailClient>();

// Repositories, sub-services and services.
builder.Services.AddScoped<INotificationRepository, PostgresNotificationRepository>();
builder.Services.AddScoped<IPreferenceRepository, PostgresPreferenceRepository>();
builder.Services.AddScoped<IPushSubscriptionRepository, PostgresPushSubscriptionRepository>();
builder.Services.AddScoped<IVapidKeyRepository, PostgresVapidKeyRepository>();
builder.Services.AddScoped<IPreferenceSubService, PreferenceSubService>();
builder.Services.AddScoped<INotificationStoreSubService, NotificationStoreSubService>();
builder.Services.AddScoped<IPushSubService, PushSubService>();
builder.Services.AddScoped<IEmailSubService, EmailSubService>();
builder.Services.AddScoped<IActorSubService, ActorSubService>();
builder.Services.AddScoped<INotificationEventsSubService, NotificationEventsSubService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<INotifyService, NotifyService>();
builder.Services.AddScoped<IUserDataExportRepository, PostgresUserDataExportRepository>();
builder.Services.AddScoped<IUserDataExportSubService, UserDataExportSubService>();
builder.Services.AddScoped<IUserDataExportService, UserDataExportService>();

// Messaging: chat and like events become notifications; handled ids are kept in the schema.
builder.AddWineMatchMessaging();
builder.AddProcessedMessageStore<NotificationsDbContext>();
builder.Services.AddHostedService<ChatStartedConsumer>();
builder.Services.AddHostedService<ChatBecamePermanentConsumer>();
builder.Services.AddHostedService<ChatRemovedConsumer>();
builder.Services.AddHostedService<TasteLikedConsumer>();
builder.Services.AddHostedService<TasteUnlikedConsumer>();
builder.Services.AddHostedService<FollowRequestedConsumer>();
builder.Services.AddHostedService<FollowRequestWithdrawnConsumer>();
builder.Services.AddHostedService<PostTaggedConsumer>();
builder.Services.AddHostedService<PostUntaggedConsumer>();
builder.Services.AddHostedService<PostCommentedConsumer>();
builder.Services.AddHostedService<PostLikedConsumer>();
builder.Services.AddHostedService<PostUnlikedConsumer>();
builder.Services.AddHostedService<PostDeletedConsumer>();
builder.Services.AddHostedService<EventInvitedConsumer>();
builder.Services.AddHostedService<EventAnsweredConsumer>();
builder.Services.AddHostedService<EventCommentedConsumer>();
builder.Services.AddHostedService<EventDeletedConsumer>();
builder.Services.AddHostedService<ContentRemovedConsumer>();

var app = builder.Build();

await app.MigrateDatabaseAsync<NotificationsDbContext>();

app.UseServiceDefaults();
app.MapControllers();

await app.RunAsync();

static void ConfigureDbContext(DbContextOptionsBuilder options)
{
    options.UseNpgsql(NotificationsDbContext.ConfigureNpgsql);
}

static void ConfigureProfilesClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Profiles);
}

/// <summary>Entry point, exposed to <c>WebApplicationFactory</c> in the tests.</summary>
public partial class Program;
