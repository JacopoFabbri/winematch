using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WineMatch.Discovery.Repositories;

/// <summary>Used by <c>dotnet ef</c> and by the query tests: creating migrations never connects to the database.</summary>
internal sealed class DiscoveryDbContextDesignTimeFactory : IDesignTimeDbContextFactory<DiscoveryDbContext>
{
    private const string PlaceholderConnectionString = "Host=localhost;Database=winematch;Username=design;Password=design";

    public DiscoveryDbContext CreateDbContext(string[] args)
    {
        return new(new DbContextOptionsBuilder<DiscoveryDbContext>().UseNpgsql(PlaceholderConnectionString, DiscoveryDbContext.ConfigureNpgsql).Options);
    }
}
