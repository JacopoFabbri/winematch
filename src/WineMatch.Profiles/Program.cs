using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WineMatch.Profiles.Clients.IMPL;
using WineMatch.Profiles.Clients.INT;
using WineMatch.Profiles.HostedServices;
using WineMatch.Profiles.Options;
using WineMatch.Profiles.Repositories;
using WineMatch.Profiles.Repositories.IMPL;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.Services.IMPL;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.IMPL;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Shared bootstrap: telemetry, health checks, service discovery, ProblemDetails with error codes.
builder.AddServiceDefaults();

// Internal API only: the browser never reaches this service, the gateway does.
builder.Services.AddControllers();

// Options.
builder.Services.AddOptions<TestAccountsOptions>().BindConfiguration(TestAccountsOptions.SectionName);
builder.Services.AddOptions<CatalogClientOptions>()
    .BindConfiguration(CatalogClientOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Infrastructure: schema "profiles" of the application database (the Aspire integration adds health check and retries).
builder.AddNpgsqlDbContext<ProfilesDbContext>(ResourceNames.Database, configureDbContextOptions: ConfigureDbContext);
builder.Services.AddSingleton(TimeProvider.System);

// Messaging: ProfileChanged tells Discovery to read a profile again; FollowRequested and FollowRequestWithdrawn go to Notifications.
builder.AddWineMatchMessaging();

// Clients: the Catalog says whether a drink exists and is approved.
builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(ConfigureCatalogClient);

// Repositories, sub-services and services.
builder.Services.AddScoped<IProfileRepository, PostgresProfileRepository>();
builder.Services.AddScoped<ITasteCardRepository, PostgresTasteCardRepository>();
builder.Services.AddScoped<IFollowRepository, PostgresFollowRepository>();
builder.Services.AddScoped<IBlockRepository, PostgresBlockRepository>();
builder.Services.AddScoped<IReportRepository, PostgresReportRepository>();
builder.Services.AddScoped<IProfilePhotoRepository, PostgresProfilePhotoRepository>();
builder.Services.AddSingleton<IProfileDraftSubService, ProfileDraftSubService>();
builder.Services.AddSingleton<ITasteScoreSubService, TasteScoreSubService>();
builder.Services.AddScoped<IDrinkCheckSubService, DrinkCheckSubService>();
builder.Services.AddScoped<IProfileStoreSubService, ProfileStoreSubService>();
builder.Services.AddScoped<IProfileSearchSubService, ProfileSearchSubService>();
builder.Services.AddScoped<ITasteCardStoreSubService, TasteCardStoreSubService>();
builder.Services.AddScoped<IUserDataSubService, UserDataSubService>();
builder.Services.AddScoped<ITestAccountSeedSubService, TestAccountSeedSubService>();
builder.Services.AddScoped<IProfileFeedSubService, ProfileFeedSubService>();
builder.Services.AddScoped<IProfileChangeSubService, ProfileChangeSubService>();
builder.Services.AddScoped<IFollowSubService, FollowSubService>();
builder.Services.AddScoped<IBlockSubService, BlockSubService>();
builder.Services.AddScoped<IReportSubService, ReportSubService>();
builder.Services.AddScoped<IFollowEventsSubService, FollowEventsSubService>();
builder.Services.AddScoped<IProfilePhotoSubService, ProfilePhotoSubService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IFollowService, FollowService>();
builder.Services.AddScoped<IBlockService, BlockService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IProfilePhotoService, ProfilePhotoService>();
builder.Services.AddScoped<ITasteCardService, TasteCardService>();
builder.Services.AddScoped<IUserDataExportRepository, PostgresUserDataExportRepository>();
builder.Services.AddScoped<IUserDataExportSubService, UserDataExportSubService>();
builder.Services.AddScoped<IUserDataExportService, UserDataExportService>();
builder.Services.AddScoped<IAgeDeclarationRepository, PostgresAgeDeclarationRepository>();
builder.Services.AddScoped<IAgeDeclarationSubService, AgeDeclarationSubService>();
builder.Services.AddScoped<IAgeDeclarationService, AgeDeclarationService>();
builder.Services.AddScoped<ISuspensionRepository, PostgresSuspensionRepository>();
builder.Services.AddScoped<ISuspensionSubService, SuspensionSubService>();
builder.Services.AddScoped<ISuspensionService, SuspensionService>();
builder.Services.AddScoped<IDrinkCountRepository, PostgresDrinkCountRepository>();
builder.Services.AddScoped<IDrinkCountSubService, DrinkCountSubService>();
builder.Services.AddScoped<IDrinkCountService, DrinkCountService>();
// The card/post counts per drink for the popularity of the catalog: at start, then once a day.
builder.Services.AddOptions<DrinkCountOptions>().BindConfiguration(DrinkCountOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddHostedService<DrinkCountScheduler>();

// Hosted services: development loads the test accounts at startup.
builder.Services.AddHostedService<TestAccountSeedHostedService>();

var app = builder.Build();

await app.MigrateDatabaseAsync<ProfilesDbContext>();

app.UseServiceDefaults();
app.MapControllers();

await app.RunAsync();

static void ConfigureDbContext(DbContextOptionsBuilder options)
{
    options.UseNpgsql(ProfilesDbContext.ConfigureNpgsql);
}

static void ConfigureCatalogClient(IServiceProvider services, HttpClient client)
{
    client.BaseAddress = new Uri(services.GetRequiredService<IOptions<CatalogClientOptions>>().Value.BaseUrl);
}

/// <summary>Entry point, exposed to <c>WebApplicationFactory</c> in the tests.</summary>
public partial class Program;
