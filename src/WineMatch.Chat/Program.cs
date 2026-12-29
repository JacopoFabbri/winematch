using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WineMatch.Chat.Clients.IMPL;
using WineMatch.Chat.Clients.INT;
using WineMatch.Chat.HostedServices;
using WineMatch.Chat.Options;
using WineMatch.Chat.Repositories;
using WineMatch.Chat.Repositories.IMPL;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.Services.IMPL;
using WineMatch.Chat.Services.INT;
using WineMatch.Chat.SubServices.IMPL;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Shared bootstrap: telemetry, health checks, service discovery, ProblemDetails with error codes.
builder.AddServiceDefaults();

// Internal API only: the browser never reaches this service, the gateway does.
builder.Services.AddControllers();

// Options.
builder.Services.AddOptions<ChatOptions>()
    .BindConfiguration(ChatOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<ServicesOptions>()
    .BindConfiguration(ServicesOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Infrastructure: schema "chat" of the application database (the Aspire integration adds health check and retries).
builder.AddNpgsqlDbContext<ChatDbContext>(ResourceNames.Database, configureDbContextOptions: ConfigureDbContext);
builder.Services.AddSingleton(TimeProvider.System);

// Clients: Profiles says whether the recipient of a new chat exists.
builder.Services.AddHttpClient<IProfilesClient, ProfilesClient>(ConfigureProfilesClient);

// Repositories, sub-services and services.
builder.Services.AddScoped<IDeviceRepository, PostgresDeviceRepository>();
builder.Services.AddScoped<IKeyPackageRepository, PostgresKeyPackageRepository>();
builder.Services.AddScoped<IConversationRepository, PostgresConversationRepository>();
builder.Services.AddScoped<IEventChatRepository, PostgresEventChatRepository>();
builder.Services.AddScoped<IConversationEventRepository, PostgresConversationEventRepository>();
builder.Services.AddScoped<IConversationEventSubService, ConversationEventSubService>();
builder.Services.AddScoped<IMessageRepository, PostgresMessageRepository>();
builder.Services.AddScoped<IChatFileRepository, PostgresChatFileRepository>();
builder.Services.AddScoped<IDeviceSubService, DeviceSubService>();
builder.Services.AddScoped<IConversationSubService, ConversationSubService>();
builder.Services.AddScoped<IEventChatSubService, EventChatSubService>();
builder.Services.AddScoped<IMessageSubService, MessageSubService>();
builder.Services.AddScoped<IChatFileSubService, ChatFileSubService>();
builder.Services.AddScoped<IChatEventsSubService, ChatEventsSubService>();
builder.Services.AddScoped<IProfileCheckSubService, ProfileCheckSubService>();
builder.Services.AddScoped<IDeviceService, DeviceService>();
builder.Services.AddScoped<IConversationService, ConversationService>();
builder.Services.AddScoped<IEventChatService, EventChatService>();
builder.Services.AddScoped<IChatMaintenanceService, ChatMaintenanceService>();
builder.Services.AddScoped<IChatPreferenceRepository, PostgresChatPreferenceRepository>();
builder.Services.AddScoped<IChatPreferenceSubService, ChatPreferenceSubService>();
builder.Services.AddScoped<IChatPreferenceService, ChatPreferenceService>();
builder.Services.AddScoped<IUserDataExportRepository, PostgresUserDataExportRepository>();
builder.Services.AddScoped<IUserDataExportSubService, UserDataExportSubService>();
builder.Services.AddScoped<IUserDataExportService, UserDataExportService>();

// Hosted services: the temporary chats are deleted after 30 days without a reply.
builder.Services.AddHostedService<ChatExpiryHostedService>();

// Messaging: Chat only publishes (no consumers).
builder.AddWineMatchMessaging();

var app = builder.Build();

await app.MigrateDatabaseAsync<ChatDbContext>();

app.UseServiceDefaults();
app.MapControllers();

await app.RunAsync();

static void ConfigureDbContext(DbContextOptionsBuilder options)
{
    options.UseNpgsql(ChatDbContext.ConfigureNpgsql);
}

static void ConfigureProfilesClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Profiles);
}

/// <summary>Entry point, exposed to <c>WebApplicationFactory</c> in the tests.</summary>
public partial class Program;
