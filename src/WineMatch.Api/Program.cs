using Microsoft.OpenApi;
using Microsoft.Extensions.Options;
using WineMatch.Api;
using WineMatch.Api.Clients;
using WineMatch.Api.Clients.IMPL;
using WineMatch.Api.HostedServices;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Consumers;
using WineMatch.Api.Mappers.IMPL;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Options;
using WineMatch.Api.Security;
using WineMatch.Api.Services.IMPL;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.IMPL;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Images;
using WineMatch.Infra.Storage;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Shared bootstrap: telemetry, health checks, service discovery, ProblemDetails with error codes.
builder.AddServiceDefaults();

// Public API for the SPA; the SPA is served from the same origin, so no CORS.
builder.Services.AddControllers();
builder.Services.AddSwaggerGen(o => o.SwaggerDoc(ApiDocs.V1, new OpenApiInfo { Title = "WineMatch API", Version = ApiDocs.V1 }));

// Options: a wrong identity provider or session configuration must stop the startup.
builder.Services.AddOptions<OidcOptions>()
    .BindConfiguration(OidcOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<AuthSessionOptions>()
    .BindConfiguration(AuthSessionOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<ServicesOptions>()
    .BindConfiguration(ServicesOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<LiveEventsOptions>()
    .BindConfiguration(LiveEventsOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<TestAccountsOptions>().BindConfiguration(TestAccountsOptions.SectionName);
builder.Services.AddOptions<EventImportOptions>()
    .BindConfiguration(EventImportOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<IdentityAdminOptions>().BindConfiguration(IdentityAdminOptions.SectionName);
builder.Services.AddOptions<LabelImagesOptions>()
    .BindConfiguration(LabelImagesOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<PlaceSearchOptions>()
    .BindConfiguration(PlaceSearchOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Behind the cluster reverse proxy: client IP and https scheme from X-Forwarded-*, trusted only from Proxy:KnownNetworks.
builder.Services.AddGatewayForwardedHeaders();

// Infrastructure: the session cookie is protected by Data Protection, whose key ring must survive restarts.
builder.Services.AddGatewayDataProtection(builder.Configuration);

// Authentication: OIDC towards Keycloak, then an own session cookie (BFF); the browser never sees tokens.
builder.Services.AddGatewayAuthentication();

// Request limits of the public API (429 RATE_LIMITED), by client network and by user.
builder.Services.AddGatewayRateLimiter();

// Infrastructure: in-memory cache for the place search.
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);

// Infrastructure: the encrypted chat attachments and the photos, written only by the gateway (local folder or S3
// bucket); photos are reduced to WebP on upload.
builder.Services.AddFileStorage();
builder.Services.AddImageProcessing();

// Clients: the internal services (service discovery) and the OpenStreetMap city search.
builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(ConfigureCatalogClient);
builder.Services.AddHttpClient<IProfilesClient, ProfilesClient>(ConfigureProfilesClient);
builder.Services.AddHttpClient<IDiscoveryClient, DiscoveryClient>(ConfigureDiscoveryClient);
builder.Services.AddHttpClient<IChatClient, ChatClient>(ConfigureChatClient);
builder.Services.AddHttpClient<INotificationsClient, NotificationsClient>(ConfigureNotificationsClient);
builder.Services.AddHttpClient<ISocialClient, SocialClient>(ConfigureSocialClient);
builder.Services.AddHttpClient<IEventsClient, EventsClient>(ConfigureEventsClient);
builder.Services.AddHttpClient<IPlaceSearchClient, PhotonPlaceSearchClient>(ConfigurePlaceSearchClient);

// Identity admin API (account deletion, user role after the age check): only where the service account is set up.
if (builder.Configuration.GetValue<bool>(IdentityAdminOptions.SectionName + ":" + nameof(IdentityAdminOptions.Enabled)))
{
    builder.Services.AddHttpClient<IIdentityAdminClient, KeycloakAdminClient>();
}
else
{
    builder.Services.AddSingleton<IIdentityAdminClient, DisabledIdentityAdminClient>();
}

// Link previews (event import) and label photos of the open sources: public addresses only, redirects checked by hand, no service discovery.
builder.Services.AddSingleton<PublicAddressConnector>();
// The resilience of the service defaults is for the internal services: a page or an image of another site is read
// once, with the client's own timeout (a failure is "no preview" or a failed label download, retried by the next round).
// RemoveAllResilienceHandlers is still experimental (EXTEXP0001): see the same choice in the Catalog.
#pragma warning disable EXTEXP0001
builder.Services.AddHttpClient<IOpenGraphClient, OpenGraphClient>(ConfigureOpenGraphClient)
    .ConfigurePrimaryHttpMessageHandler(CreateOpenGraphHandler)
    .RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

// Mappers between internal models and the public v1 DTOs, and the flows over more than one service.
builder.Services.AddSingleton<IV1Mapper, V1Mapper>();
builder.Services.AddScoped<IProfileViewService, ProfileViewService>();
builder.Services.AddScoped<ITasteCardViewService, TasteCardViewService>();
builder.Services.AddScoped<IPoolViewService, PoolViewService>();
builder.Services.AddSingleton<IChatV1Mapper, ChatV1Mapper>();
builder.Services.AddSingleton<INotificationsV1Mapper, NotificationsV1Mapper>();
builder.Services.AddScoped<IDisplayNameSubService, DisplayNameSubService>();
builder.Services.AddSingleton<IChatFileStorageSubService, ChatFileStorageSubService>();
builder.Services.AddSingleton<ILiveHubSubService, LiveHubSubService>();
builder.Services.AddScoped<IChatViewService, ChatViewService>();
builder.Services.AddScoped<IChatFileService, ChatFileService>();
builder.Services.AddScoped<INotificationViewService, NotificationViewService>();
builder.Services.AddScoped<ILiveEventService, LiveEventService>();
builder.Services.AddSingleton<ISocialV1Mapper, SocialV1Mapper>();
builder.Services.AddSingleton<IModerationV1Mapper, ModerationV1Mapper>();
builder.Services.AddSingleton<IPhotoSubService, PhotoSubService>();
builder.Services.AddSingleton<IPostUploadReaderSubService, PostUploadReaderSubService>();
builder.Services.AddScoped<IPhotoAccessSubService, PhotoAccessSubService>();
builder.Services.AddScoped<IBlockCheckSubService, BlockCheckSubService>();
builder.Services.AddScoped<IProfilePhotoService, ProfilePhotoService>();
builder.Services.AddScoped<IPostViewService, PostViewService>();
builder.Services.AddScoped<ISuspensionSubService, SuspensionSubService>();
builder.Services.AddScoped<IReportedContentSubService, ReportedContentSubService>();
builder.Services.AddScoped<IModerationEventsSubService, ModerationEventsSubService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IModerationService, ModerationService>();
builder.Services.AddSingleton<IAccountExportSubService, AccountExportSubService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddSingleton<ICspReportSubService, CspReportSubService>();
builder.Services.AddSingleton<ICspReportService, CspReportService>();
builder.Services.AddScoped<IAgeVerificationService, AgeVerificationService>();
builder.Services.AddScoped<ITestAccountSocialSeedSubService, TestAccountSocialSeedSubService>();
builder.Services.AddScoped<ITestAccountEventSeedSubService, TestAccountEventSeedSubService>();
builder.Services.AddSingleton<IEventsV1Mapper, EventsV1Mapper>();
builder.Services.AddSingleton<IEventUploadReaderSubService, EventUploadReaderSubService>();
builder.Services.AddScoped<IEventImportSubService, EventImportSubService>();
builder.Services.AddScoped<IEventChatSubService, EventChatSubService>();
builder.Services.AddScoped<IEventViewService, EventViewService>();
builder.Services.AddScoped<IEventChatService, EventChatService>();
builder.Services.AddScoped<ILabelImageDownloadSubService, LabelImageDownloadSubService>();
builder.Services.AddScoped<ILabelImageService, LabelImageService>();
builder.Services.AddScoped<ISourceRemovalService, SourceRemovalService>();

// Hosted services: in development the photos and posts of the test accounts; the label photos of imported drinks.
builder.Services.AddHostedService<TestAccountSocialSeedHostedService>();
builder.Services.AddHostedService<LabelImageFetchHostedService>();

// Messaging: chat and notification events go to the open pages (SSE), the answers of an event to its group chat. One gateway instance: a shared queue is
// enough; handled ids are kept in memory (a repeat after a restart only re-sends a harmless refresh).
builder.AddWineMatchMessaging();
builder.AddMemoryProcessedMessageStore();
builder.Services.AddHostedService<ChatMessageSentConsumer>();
builder.Services.AddHostedService<ChatReadConsumer>();
builder.Services.AddHostedService<ChatTypingConsumer>();
builder.Services.AddHostedService<ChatStartedConsumer>();
builder.Services.AddHostedService<ChatBecamePermanentConsumer>();
builder.Services.AddHostedService<ChatRemovedConsumer>();
builder.Services.AddHostedService<ChatMembersChangedConsumer>();
builder.Services.AddHostedService<EventAnsweredConsumer>();
builder.Services.AddHostedService<EventDeletedConsumer>();
builder.Services.AddHostedService<NotificationCreatedConsumer>();

var app = builder.Build();

// First middleware: everything after it (OIDC redirects, cookies, logs) sees the original scheme and client.
app.UseForwardedHeaders();
app.UseServiceDefaults();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
// After the authentication: some limits count by user.
app.UseRateLimiter();
app.UseMiddleware<CsrfHeaderMiddleware>();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync();

static void ConfigureCatalogClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Catalog);
}

static void ConfigureProfilesClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Profiles);
}

static void ConfigureDiscoveryClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Discovery);
}

static void ConfigureChatClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Chat);
}

static void ConfigureNotificationsClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Notifications);
}

static void ConfigureSocialClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Social);
}

static void ConfigureEventsClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Events);
}

static void ConfigureOpenGraphClient(IServiceProvider services, HttpClient client)
{
    client.Timeout = services.GetRequiredService<IOptions<EventImportOptions>>().Value.Timeout;
    // Wikimedia and Open Food Facts ask clients to identify themselves: the product and its public site, no contact data.
    client.DefaultRequestHeaders.UserAgent.ParseAdd("WineMatch/1.0 (+https://winematch.app.pacoaccess.com)");
    client.DefaultRequestHeaders.Accept.ParseAdd("text/html,image/*;q=0.8");
}

/// <summary>No automatic redirects and no proxy: every hop is checked, every connection goes to a public address.</summary>
static HttpMessageHandler CreateOpenGraphHandler(IServiceProvider services)
{
    var connector = services.GetRequiredService<PublicAddressConnector>();
    return new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false, ConnectCallback = connector.ConnectAsync };
}

/// <summary>Photon asks clients to identify themselves: a generic product name, no contact data.</summary>
static void ConfigurePlaceSearchClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<PlaceSearchOptions>>().Value.BaseUrl);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("WineMatch/1.0");
}

/// <summary>Entry point, exposed to <c>WebApplicationFactory</c> in the tests.</summary>
public partial class Program;
