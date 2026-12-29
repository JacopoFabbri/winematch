using Microsoft.EntityFrameworkCore;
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

// Infrastructure: schema "catalog" of the application database (the Aspire integration adds health check and retries).
builder.AddNpgsqlDbContext<CatalogDbContext>(ResourceNames.Database, configureDbContextOptions: ConfigureDbContext);
builder.Services.AddSingleton(TimeProvider.System);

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

// Hosted services: the curated drinks are loaded before the service answers.
builder.Services.AddHostedService<CatalogSeedHostedService>();

var app = builder.Build();

await app.MigrateDatabaseAsync<CatalogDbContext>();

app.UseServiceDefaults();
app.MapControllers();

await app.RunAsync();

static void ConfigureDbContext(DbContextOptionsBuilder options)
{
    options.UseNpgsql(CatalogDbContext.ConfigureNpgsql);
}

/// <summary>Entry point, exposed to <c>WebApplicationFactory</c> in the tests.</summary>
public partial class Program;
