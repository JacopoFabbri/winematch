using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories;

/// <summary>Schema <c>profiles</c> of the application database: only this service writes it.</summary>
public sealed class ProfilesDbContext : DbContext
{
    public const string Schema = "profiles";

    private const int EnumMaxLength = 16;

    public DbSet<Profile> Profiles
    {
        get
        {
            return Set<Profile>();
        }
    }

    public DbSet<TasteEntry> Entries
    {
        get
        {
            return Set<TasteEntry>();
        }
    }

    public DbSet<Vintage> Vintages
    {
        get
        {
            return Set<Vintage>();
        }
    }

    public DbSet<Follow> Follows
    {
        get
        {
            return Set<Follow>();
        }
    }

    public DbSet<ProfilePhoto> Photos
    {
        get
        {
            return Set<ProfilePhoto>();
        }
    }

    public ProfilesDbContext(DbContextOptions<ProfilesDbContext> options) : base(options)
    {
    }

    public static void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql)
    {
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Schema);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        var profile = modelBuilder.Entity<Profile>();
        profile.ToTable("profiles");
        profile.HasKey(p => p.UserId);
        profile.Property(p => p.UserId).HasMaxLength(Profile.UserIdMaxLength);
        profile.Property(p => p.DisplayName).HasMaxLength(Profile.DisplayNameMaxLength);
        profile.Property(p => p.Gender).HasConversion<string>().HasMaxLength(EnumMaxLength);
        profile.Property(p => p.CityOsmId).HasMaxLength(Profile.OsmIdMaxLength);
        profile.Property(p => p.CityName).HasMaxLength(Profile.CityNameMaxLength);
        profile.Property(p => p.CityRegion).HasMaxLength(Profile.CityNameMaxLength);
        profile.Property(p => p.CountryCode).HasMaxLength(Profile.CountryCodeLength).IsFixedLength();
        profile.Property(p => p.Bio).HasMaxLength(Profile.BioMaxLength);
        // Pool filters: country, city, age (birth date), gender.
        profile.HasIndex(p => new { p.CountryCode, p.CityOsmId });
        profile.HasIndex(p => p.BirthDate);
        // Keyset cursor of the Discovery sync.
        profile.HasIndex(p => new { p.ChangedAt, p.UserId });

        var entry = modelBuilder.Entity<TasteEntry>();
        entry.ToTable("taste_entries");
        entry.HasKey(e => new { e.UserId, e.DrinkId });
        entry.Property(e => e.UserId).HasMaxLength(Profile.UserIdMaxLength);
        entry.Property(e => e.Category).HasConversion<string>().HasMaxLength(EnumMaxLength);
        entry.Property(e => e.Note).HasMaxLength(TasteEntry.NoteMaxLength);
        // The ranking of a category is read and shifted by position. Not unique: a shift moves many rows in one
        // statement and PostgreSQL would check a unique index row by row.
        entry.HasIndex(e => new { e.UserId, e.Category, e.Position });
        entry.HasIndex(e => e.DrinkId);

        var vintage = modelBuilder.Entity<Vintage>();
        vintage.ToTable("vintages");
        vintage.HasKey(v => new { v.UserId, v.DrinkId, v.Year });
        vintage.Property(v => v.UserId).HasMaxLength(Profile.UserIdMaxLength);
        vintage.Property(v => v.Note).HasMaxLength(TasteEntry.NoteMaxLength);
        vintage.HasOne<TasteEntry>().WithMany().HasForeignKey(v => new { v.UserId, v.DrinkId }).OnDelete(DeleteBehavior.Cascade);

        var follow = modelBuilder.Entity<Follow>();
        follow.ToTable("follows");
        follow.HasKey(f => new { f.FollowerId, f.FolloweeId });
        follow.Property(f => f.FollowerId).HasMaxLength(Profile.UserIdMaxLength);
        follow.Property(f => f.FolloweeId).HasMaxLength(Profile.UserIdMaxLength);
        follow.Property(f => f.Status).HasConversion<string>().HasMaxLength(EnumMaxLength);
        // Followers and requests of a user; the key already serves the users a user follows.
        follow.HasIndex(f => new { f.FolloweeId, f.Status });

        var photo = modelBuilder.Entity<ProfilePhoto>();
        photo.ToTable("profile_photos");
        photo.HasKey(p => p.Id);
        photo.Property(p => p.UserId).HasMaxLength(Profile.UserIdMaxLength);
        photo.HasIndex(p => new { p.UserId, p.Position });
    }
}
