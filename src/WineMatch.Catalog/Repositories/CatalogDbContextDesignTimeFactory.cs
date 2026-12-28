using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WineMatch.Catalog.Repositories;

/// <summary>Used by <c>dotnet ef</c> and by the query tests: creating migrations never connects to the database.</summary>
internal sealed class CatalogDbContextDesignTimeFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    private const string PlaceholderConnectionString = "Host=localhost;Database=winematch;Username=design;Password=design";

    public CatalogDbContext CreateDbContext(string[] args)
    {
        return new(new DbContextOptionsBuilder<CatalogDbContext>().UseNpgsql(PlaceholderConnectionString, CatalogDbContext.ConfigureNpgsql).Options);
    }
}
