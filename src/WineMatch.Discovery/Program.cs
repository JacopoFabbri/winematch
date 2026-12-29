using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WineMatch.Discovery.Clients.IMPL;
using WineMatch.Discovery.Clients.INT;
using WineMatch.Discovery.Consumers;
using WineMatch.Discovery.HostedServices;
using WineMatch.Discovery.Options;
using WineMatch.Discovery.Repositories;
using WineMatch.Discovery.Repositories.IMPL;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.Discovery.Services.IMPL;
using WineMatch.Discovery.Services.INT;
using WineMatch.Discovery.SubServices.IMPL;
using WineMatch.Discovery.SubServices.INT;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Shared bootstrap: telemetry, health checks, service discovery, ProblemDetails with error codes.
builder.AddServiceDefaults();

// Internal API only: the browser never reaches this service, the gateway does.
builder.Services.AddControllers();

// Options.
builder.Services.AddOptions<DiscoveryOptions>()
    .BindConfiguration(DiscoveryOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<ServicesOptions>()
    .BindConfiguration(ServicesOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Infrastructure: schema "discovery" of the application database (the Aspire integration adds health check and retries).
builder.AddNpgsqlDbContext<DiscoveryDbContext>(ResourceNames.Database, configureDbContextOptions: ConfigureDbContext);
builder.Services.AddSingleton(TimeProvider.System);

// Clients: Profiles owns profiles and cards, the Catalog the drink attributes.
builder.Services.AddHttpClient<IProfilesClient, ProfilesClient>(ConfigureProfilesClient);
builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(ConfigureCatalogClient);

// Repositories, sub-services and services.
builder.Services.AddScoped<ICandidateRepository, PostgresCandidateRepository>();
builder.Services.AddScoped<IPoolStateRepository, PostgresPoolStateRepository>();
builder.Services.AddScoped<ILikeRepository, PostgresLikeRepository>();
builder.Services.AddSingleton<ITasteVectorSubService, TasteVectorSubService>();
builder.Services.AddSingleton<IPoolRankingSubService, PoolRankingSubService>();
builder.Services.AddScoped<IProfileSourceSubService, ProfileSourceSubService>();
builder.Services.AddScoped<ICandidateStoreSubService, CandidateStoreSubService>();
builder.Services.AddScoped<IPoolSettingsSubService, PoolSettingsSubService>();
builder.Services.AddScoped<IPoolQuerySubService, PoolQuerySubService>();
builder.Services.AddScoped<ILikeSubService, LikeSubService>();
builder.Services.AddScoped<ILikeEventsSubService, LikeEventsSubService>();
builder.Services.AddScoped<IUserDataSubService, UserDataSubService>();
builder.Services.AddScoped<ICandidateSyncService, CandidateSyncService>();
builder.Services.AddScoped<IPoolService, PoolService>();
builder.Services.AddScoped<ILikeService, LikeService>();
builder.Services.AddScoped<IUserDataExportRepository, PostgresUserDataExportRepository>();
builder.Services.AddScoped<IUserDataExportSubService, UserDataExportSubService>();
builder.Services.AddScoped<IUserDataExportService, UserDataExportService>();

// Hosted services: the periodic sync catches the changes whose event was lost.
builder.Services.AddHostedService<CandidateSyncHostedService>();

// Messaging: ProfileChanged rebuilds a candidate; handled ids are kept in the schema.
builder.AddWineMatchMessaging();
builder.AddProcessedMessageStore<DiscoveryDbContext>();
builder.Services.AddHostedService<ProfileChangedConsumer>();

var app = builder.Build();

await app.MigrateDatabaseAsync<DiscoveryDbContext>();

app.UseServiceDefaults();
app.MapControllers();

await app.RunAsync();

static void ConfigureDbContext(DbContextOptionsBuilder options)
{
    options.UseNpgsql(DiscoveryDbContext.ConfigureNpgsql);
}

static void ConfigureProfilesClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Profiles);
}

static void ConfigureCatalogClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<ServicesOptions>>().Value.Catalog);
}

/// <summary>Entry point, exposed to <c>WebApplicationFactory</c> in the tests.</summary>
public partial class Program;
