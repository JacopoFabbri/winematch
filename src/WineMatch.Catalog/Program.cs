using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WineMatch.Catalog.Clients.IMPL;
using WineMatch.Catalog.Clients.INT;
using WineMatch.Catalog.Consumers;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.HostedServices;
using WineMatch.Catalog.Options;
using WineMatch.Catalog.Repositories;
using WineMatch.Catalog.Repositories.IMPL;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.Services.IMPL;
using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.IMPL;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Shared bootstrap: telemetry, health checks, service discovery, ProblemDetails with error codes.
builder.AddServiceDefaults();

// Internal API only: the browser never reaches this service, the gateway does.
builder.Services.AddControllers();

// Options.
builder.Services.AddOptions<CatalogOptions>()
    .BindConfiguration(CatalogOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<CatalogImportOptions>()
    .BindConfiguration(CatalogImportOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Infrastructure: schema "catalog" of the application database (the Aspire integration adds health check and retries).
builder.AddNpgsqlDbContext<CatalogDbContext>(ResourceNames.Database, configureDbContextOptions: ConfigureDbContext);
builder.Services.AddSingleton(TimeProvider.System);

// Clients of the open sources: their own retries (429, 5xx), not the standard resilience of the internal clients.
// The open sources are slow (a SPARQL query takes tens of seconds) and have their own retry in the client, which
// honours Retry-After: the standard resilience of the service defaults (10 s per attempt, 30 s in all) is removed.
// RemoveAllResilienceHandlers is still marked experimental (EXTEXP0001): the only way to undo a default of
// ConfigureHttpClientDefaults for one client. Open point: drop the suppression when the API becomes stable.
#pragma warning disable EXTEXP0001
builder.Services.AddHttpClient<IOpenFoodFactsClient, OpenFoodFactsClient>(ConfigureOpenFoodFacts)
    .RemoveAllResilienceHandlers();
builder.Services.AddHttpClient<IWikidataClient, WikidataClient>(ConfigureWikimedia)
    .RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

// Repositories, sub-services and services.
builder.Services.AddScoped<IDrinkRepository, PostgresDrinkRepository>();
builder.Services.AddSingleton<IDrinkDraftSubService, DrinkDraftSubService>();
builder.Services.AddScoped<IDrinkQuerySubService, DrinkQuerySubService>();
builder.Services.AddScoped<IDrinkProposalSubService, DrinkProposalSubService>();
builder.Services.AddScoped<IDrinkReviewSubService, DrinkReviewSubService>();
builder.Services.AddSingleton<ILabelTextSubService, LabelTextSubService>();
builder.Services.AddScoped<ILabelMatchSubService, LabelMatchSubService>();
builder.Services.AddScoped<ICatalogSeedSubService, CatalogSeedSubService>();
builder.Services.AddScoped<IDrinkService, DrinkService>();
builder.Services.AddScoped<ICatalogSeedService, CatalogSeedService>();
builder.Services.AddScoped<IDrinkSourceSubService, DrinkSourceSubService>();
builder.Services.AddScoped<IDrinkSourceService, DrinkSourceService>();
builder.Services.AddScoped<ILabelImageSubService, LabelImageSubService>();
builder.Services.AddScoped<IImportRunSubService, ImportRunSubService>();
builder.Services.AddScoped<IImportStoreSubService, ImportStoreSubService>();
builder.Services.AddScoped<IOffImportSubService, OffImportSubService>();
builder.Services.AddScoped<IWikidataImportSubService, WikidataImportSubService>();
builder.Services.AddScoped<ICatalogImportService, CatalogImportService>();
builder.Services.AddScoped<IUserDataExportRepository, PostgresUserDataExportRepository>();
builder.Services.AddScoped<IUserDataExportSubService, UserDataExportSubService>();
builder.Services.AddScoped<IUserDataExportService, UserDataExportService>();
builder.Services.AddScoped<IDrinkPopularitySubService, DrinkPopularitySubService>();
builder.Services.AddScoped<IDrinkPopularityService, DrinkPopularityService>();

// Hosted services: the curated drinks are loaded before the service answers.
builder.Services.AddHostedService<CatalogSeedHostedService>();
builder.Services.AddHostedService<CatalogImportScheduler>();

// Messaging: the card and post counts of Profiles and Social order the catalog by popularity; handled ids in the schema.
builder.AddWineMatchMessaging();
builder.AddProcessedMessageStore<CatalogDbContext>();
builder.Services.AddHostedService<DrinkCardCountChangedConsumer>();
builder.Services.AddHostedService<DrinkPostCountChangedConsumer>();

var app = builder.Build();

await app.MigrateDatabaseAsync<CatalogDbContext>();

app.UseServiceDefaults();
app.MapControllers();

await app.RunAsync();

static void ConfigureDbContext(DbContextOptionsBuilder options)
{
    options.UseNpgsql(CatalogDbContext.ConfigureNpgsql);
}

static void ConfigureOpenFoodFacts(IServiceProvider services, HttpClient http)
{
    var options = services.GetRequiredService<IOptions<CatalogImportOptions>>().Value;
    http.BaseAddress = new Uri(options.OpenFoodFactsUrl);
    http.Timeout = ImportHttp.Timeout;
    http.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
}

static void ConfigureWikimedia(IServiceProvider services, HttpClient http)
{
    var options = services.GetRequiredService<IOptions<CatalogImportOptions>>().Value;
    http.Timeout = ImportHttp.Timeout;
    http.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
}

/// <summary>Entry point, exposed to <c>WebApplicationFactory</c> in the tests.</summary>
public partial class Program;
