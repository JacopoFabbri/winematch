using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WineMatch.Notifications.Repositories;

/// <summary>Used by <c>dotnet ef</c> and by the query tests: creating migrations never connects to the database.</summary>
internal sealed class NotificationsDbContextDesignTimeFactory : IDesignTimeDbContextFactory<NotificationsDbContext>
{
    private const string PlaceholderConnectionString = "Host=localhost;Database=winematch;Username=design;Password=design";

    public NotificationsDbContext CreateDbContext(string[] args)
    {
        return new(new DbContextOptionsBuilder<NotificationsDbContext>().UseNpgsql(PlaceholderConnectionString, NotificationsDbContext.ConfigureNpgsql).Options);
    }
}
