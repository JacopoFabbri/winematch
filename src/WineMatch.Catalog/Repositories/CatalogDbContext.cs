using Microsoft.EntityFrameworkCore;
using WineMatch.Catalog.Models;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Catalog.Repositories;

/// <summary>
/// Schema <c>catalog</c> of the application database: only this service writes it. Its migrations history lives in
/// the same schema, so every service migrates on its own.
/// </summary>
public sealed class CatalogDbContext : DbContext
{
    public const string Schema = "catalog";

    private const int EnumMaxLength = 16;

    public DbSet<Drink> Drinks
    {
        get
        {
            return Set<Drink>();
        }
    }

    public DbSet<ImportRun> ImportRuns
    {
        get
        {
            return Set<ImportRun>();
        }
    }

    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options)
    {
    }

    public static void ConfigureNpgsql(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder npgsql)
    {
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Schema);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasPostgresExtension("pg_trgm");

        var drink = modelBuilder.Entity<Drink>();
        drink.ToTable("drinks");
        drink.HasKey(d => d.Id);
        drink.Property(d => d.Id).ValueGeneratedNever();
        drink.Property(d => d.Category).HasConversion<string>().HasMaxLength(EnumMaxLength);
        drink.Property(d => d.Status).HasConversion<string>().HasMaxLength(EnumMaxLength);
        drink.Property(d => d.Source).HasConversion<string>().HasMaxLength(EnumMaxLength);
        drink.Property(d => d.Name).HasMaxLength(Drink.NameMaxLength);
        drink.Property(d => d.Producer).HasMaxLength(Drink.ProducerMaxLength);
        drink.Property(d => d.Style).HasMaxLength(Drink.StyleMaxLength);
        drink.Property(d => d.Region).HasMaxLength(Drink.RegionMaxLength);
        drink.Property(d => d.Country).HasMaxLength(Drink.CountryLength).IsFixedLength();
        drink.Property(d => d.Abv).HasPrecision(4, 1);
        drink.Property(d => d.ProposedBy).HasMaxLength(Drink.UserIdMaxLength);
        drink.Property(d => d.SearchText).HasMaxLength(Drink.SearchTextMaxLength);
        drink.Property(d => d.DedupKey).HasMaxLength(Drink.DedupKeyMaxLength);
        drink.Property(d => d.ExternalId).HasMaxLength(Drink.ExternalIdMaxLength);
        drink.Property(d => d.ImportedName).HasMaxLength(Drink.NameMaxLength);
        drink.Property(d => d.ImageState).HasConversion<string>().HasMaxLength(EnumMaxLength);
        drink.Property(d => d.ImageSourceUrl).HasMaxLength(Drink.ImageUrlMaxLength);
        drink.Property(d => d.ImageCredit).HasMaxLength(Drink.ImageCreditMaxLength);
        drink.Property(d => d.ImageLicense).HasMaxLength(Drink.ImageLicenseMaxLength);
        drink.Property(d => d.ImagePage).HasMaxLength(Drink.ImagePageMaxLength);
        drink.Ignore(d => d.IsListed);

        // Search: LIKE '%text%' and similarity on the normalized text, answered by the trigram index.
        drink.HasIndex(d => d.SearchText, "IX_drinks_SearchText_trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
        drink.HasIndex(d => new { d.Status, d.Category, d.Name });
        drink.HasIndex(d => new { d.ProposedBy, d.CreatedAt });
        // The catalog without a search: the most used first (see Drink.Popularity).
        drink.HasIndex(d => new { d.Popularity, d.ExternalPopularity, d.Name });

        // Imports: one row per source id, and the duplicates under another source are skipped by name and producer.
        drink.HasIndex(d => d.ExternalId).IsUnique().HasFilter("\"ExternalId\" IS NOT NULL");
        drink.HasIndex(d => new { d.Category, d.DedupKey });

        // The gateway's download queue of label photos.
        drink.HasIndex(d => new { d.ImageState, d.ImageAttempts, d.CreatedAt });

        var run = modelBuilder.Entity<ImportRun>();
        run.ToTable("import_runs");
        run.HasKey(r => r.Source);
        run.Property(r => r.Source).HasConversion<string>().HasMaxLength(EnumMaxLength);
        run.Property(r => r.ErrorCode).HasMaxLength(ImportRun.ErrorCodeMaxLength);

        // Deduplication of the consumers (DrinkCardCountChanged, DrinkPostCountChanged).
        modelBuilder.MapProcessedMessages();
    }
}
