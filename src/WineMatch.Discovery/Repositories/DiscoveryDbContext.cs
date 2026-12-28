using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using WineMatch.Discovery.Models;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Discovery.Repositories;

/// <summary>Schema <c>discovery</c> of the application database: only this service writes it.</summary>
public sealed class DiscoveryDbContext : DbContext
{
    public const string Schema = "discovery";

    private const int UserIdMaxLength = Candidate.UserIdMaxLength;

    public DbSet<Candidate> Candidates
    {
        get
        {
            return Set<Candidate>();
        }
    }

    public DbSet<PoolSettings> Settings
    {
        get
        {
            return Set<PoolSettings>();
        }
    }

    public DbSet<SeenProfile> Seen
    {
        get
        {
            return Set<SeenProfile>();
        }
    }

    public DbSet<TasteLike> Likes
    {
        get
        {
            return Set<TasteLike>();
        }
    }

    public DbSet<SyncCursor> Cursors
    {
        get
        {
            return Set<SyncCursor>();
        }
    }

    public DiscoveryDbContext(DbContextOptions<DiscoveryDbContext> options) : base(options)
    {
    }

    public static void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql)
    {
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Schema);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.MapProcessedMessages();

        var candidate = modelBuilder.Entity<Candidate>();
        candidate.ToTable("candidates");
        candidate.HasKey(c => c.UserId);
        candidate.Ignore(c => c.Vector);
        candidate.Property(c => c.UserId).HasMaxLength(UserIdMaxLength);
        candidate.Property(c => c.CountryCode).HasMaxLength(Candidate.CountryCodeLength).IsFixedLength();
        candidate.Property(c => c.CityOsmId).HasMaxLength(Candidate.OsmIdMaxLength);
        candidate.Property(c => c.Gender).HasMaxLength(Candidate.GenderMaxLength);
        // The pool filters by country (and city) and age, newest change first.
        candidate.HasIndex(c => new { c.CountryCode, c.BirthDate });
        candidate.HasIndex(c => c.ChangedAt);

        var settings = modelBuilder.Entity<PoolSettings>();
        settings.ToTable("pool_settings");
        settings.HasKey(s => s.UserId);
        settings.Property(s => s.UserId).HasMaxLength(UserIdMaxLength);
        settings.Property(s => s.CountryCode).HasMaxLength(Candidate.CountryCodeLength).IsFixedLength();
        settings.Property(s => s.CityOsmId).HasMaxLength(Candidate.OsmIdMaxLength);
        settings.Property(s => s.CityName).HasMaxLength(PoolSettings.CityNameMaxLength);
        settings.Property(s => s.MinAgeFilter).HasColumnName("MinAge");
        settings.Property(s => s.MaxAgeFilter).HasColumnName("MaxAge");

        var seen = modelBuilder.Entity<SeenProfile>();
        seen.ToTable("seen_profiles");
        seen.HasKey(s => new { s.ViewerId, s.SeenUserId });
        seen.Property(s => s.ViewerId).HasMaxLength(UserIdMaxLength);
        seen.Property(s => s.SeenUserId).HasMaxLength(UserIdMaxLength);
        // The deletion of a user removes the rows where they were seen too.
        seen.HasIndex(s => s.SeenUserId);

        var like = modelBuilder.Entity<TasteLike>();
        like.ToTable("likes");
        like.HasKey(l => new { l.FromUserId, l.ToUserId });
        like.Property(l => l.FromUserId).HasMaxLength(UserIdMaxLength);
        like.Property(l => l.ToUserId).HasMaxLength(UserIdMaxLength);
        // "Likes received", newest first.
        like.HasIndex(l => new { l.ToUserId, l.CreatedAt });

        var cursor = modelBuilder.Entity<SyncCursor>();
        cursor.ToTable("sync_cursors");
        cursor.HasKey(c => c.Name);
        cursor.Property(c => c.Name).HasMaxLength(SyncCursor.NameMaxLength);
        cursor.Property(c => c.UserId).HasMaxLength(UserIdMaxLength);
    }
}
