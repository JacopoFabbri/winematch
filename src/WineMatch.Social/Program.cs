using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Persistence;
using WineMatch.Social.Clients.IMPL;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Options;
using WineMatch.Social.Repositories;
using WineMatch.Social.Repositories.IMPL;
using WineMatch.Social.Repositories.INT;
using WineMatch.Social.Services.IMPL;
using WineMatch.Social.Services.INT;
using WineMatch.Social.SubServices.IMPL;
using WineMatch.Social.SubServices.INT;
using WineMatch.Social.HostedServices;

var builder = WebApplication.CreateBuilder(args);

// Shared bootstrap: telemetry, health checks, service discovery, ProblemDetails with error codes.
builder.AddServiceDefaults();

// Internal API only: the browser never reaches this service, the gateway does.
builder.Services.AddControllers();

// Options.
builder.Services.AddOptions<ServicesOptions>()
    .BindConfiguration(ServicesOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Infrastructure: schema "social" of the application database (the Aspire integration adds health check and retries).
builder.AddNpgsqlDbContext<SocialDbContext>(ResourceNames.Database, configureDbContextOptions: ConfigureDbContext);
builder.Services.AddSingleton(TimeProvider.System);

// Clients: Profiles owns the follows (who sees a post, who can be tagged), Catalog the drinks.
builder.Services.AddHttpClient<IProfilesClient, ProfilesClient>(ConfigureProfilesClient);
builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(ConfigureCatalogClient);

// Repositories, sub-services and services.
builder.Services.AddScoped<IPostRepository, PostgresPostRepository>();
builder.Services.AddScoped<IPostLikeRepository, PostgresPostLikeRepository>();
builder.Services.AddScoped<IPostCommentRepository, PostgresPostCommentRepository>();
builder.Services.AddScoped<IPostAccessSubService, PostAccessSubService>();
builder.Services.AddScoped<IPostDraftSubService, PostDraftSubService>();
builder.Services.AddScoped<IPostStoreSubService, PostStoreSubService>();
builder.Services.AddScoped<IPostFeedSubService, PostFeedSubService>();
builder.Services.AddScoped<IPostLikeSubService, PostLikeSubService>();
builder.Services.AddScoped<IPostCommentSubService, PostCommentSubService>();
builder.Services.AddScoped<IBlockedUsersSubService, BlockedUsersSubService>();
builder.Services.AddScoped<ISocialEventsSubService, SocialEventsSubService>();
builder.Services.AddScoped<IUserDataSubService, UserDataSubService>();
builder.Services.AddScoped<IPostService, PostService>();
builder.Services.AddScoped<IPostInteractionService, PostInteractionService>();
builder.Services.AddScoped<ISocialMaintenanceService, SocialMaintenanceService>();
builder.Services.AddScoped<IUserDataExportRepository, PostgresUserDataExportRepository>();
builder.Services.AddScoped<IUserDataExportSubService, UserDataExportSubService>();
builder.Services.AddScoped<IUserDataExportService, UserDataExportService>();
builder.Services.AddScoped<IDrinkCountRepository, PostgresDrinkCountRepository>();
builder.Services.AddScoped<IDrinkCountSubService, DrinkCountSubService>();
builder.Services.AddScoped<IDrinkCountService, DrinkCountService>();
// The card/post counts per drink for the popularity of the catalog: at start, then once a day.
builder.Services.AddOptions<DrinkCountOptions>().BindConfiguration(DrinkCountOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddHostedService<DrinkCountScheduler>();

// Messaging: likes, comments, tags and deletions go to Notifications (Social has no consumers).
builder.AddWineMatchMessaging();

var app = builder.Build();

await app.MigrateDatabaseAsync<SocialDbContext>();

app.UseServiceDefaults();
app.MapControllers();

await app.RunAsync();

static void ConfigureDbContext(DbContextOptionsBuilder options)
{
    options.UseNpgsql(SocialDbContext.ConfigureNpgsql);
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
