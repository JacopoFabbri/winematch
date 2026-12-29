using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using WineMatch.Events.Models;

namespace WineMatch.Events.Repositories;

/// <summary>Schema <c>events</c> of the application database: only this service writes it.</summary>
public sealed class EventsDbContext : DbContext
{
    public const string Schema = "events";

    private const int EnumMaxLength = 16;
    private const int CountryCodeLength = 2;

    public DbSet<SocialEvent> Events
    {
        get
        {
            return Set<SocialEvent>();
        }
    }

    public DbSet<EventPhoto> Photos
    {
        get
        {
            return Set<EventPhoto>();
        }
    }

    public DbSet<EventInvitation> Invitations
    {
        get
        {
            return Set<EventInvitation>();
        }
    }

    public DbSet<EventResponse> Responses
    {
        get
        {
            return Set<EventResponse>();
        }
    }

    public DbSet<EventComment> Comments
    {
        get
        {
            return Set<EventComment>();
        }
    }

    public DbSet<PoolEventSeen> PoolSeen
    {
        get
        {
            return Set<PoolEventSeen>();
        }
    }

    public EventsDbContext(DbContextOptions<EventsDbContext> options) : base(options)
    {
    }

    public static void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql)
    {
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Schema);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        var item = modelBuilder.Entity<SocialEvent>();
        item.ToTable("events");
        item.HasKey(e => e.Id);
        item.Ignore(e => e.Place);
        item.Ignore(e => e.City);
        item.Ignore(e => e.Options);
        item.Ignore(e => e.IsPublic);
        item.Property(e => e.OrganizerId).HasMaxLength(SocialEvent.UserIdMaxLength);
        item.Property(e => e.Title).HasMaxLength(SocialEvent.TitleMaxLength);
        item.Property(e => e.Description).HasMaxLength(SocialEvent.DescriptionMaxLength);
        item.Property(e => e.Visibility).HasConversion<string>().HasMaxLength(EnumMaxLength);
        item.Property(e => e.CityOsmId).HasMaxLength(SocialEvent.OsmIdMaxLength);
        item.Property(e => e.CityName).HasMaxLength(SocialEvent.NameMaxLength);
        item.Property(e => e.CountryCode).HasMaxLength(CountryCodeLength);
        item.Property(e => e.PlaceId).HasMaxLength(SocialEvent.OsmIdMaxLength);
        item.Property(e => e.PlaceName).HasMaxLength(SocialEvent.NameMaxLength);
        item.Property(e => e.PlaceCity).HasMaxLength(SocialEvent.NameMaxLength);
        item.Property(e => e.PlaceCountryCode).HasMaxLength(CountryCodeLength);
        item.Property(e => e.SourceUrl).HasMaxLength(SocialEvent.UrlMaxLength);
        // The Events section and the pool: upcoming public events of a country, soonest first.
        item.HasIndex(e => new { e.Visibility, e.CountryCode, e.StartsAt, e.Id });
        // The events of an organizer (profile page and user data deletion).
        item.HasIndex(e => new { e.OrganizerId, e.StartsAt });

        var photo = modelBuilder.Entity<EventPhoto>();
        photo.ToTable("event_photos");
        photo.HasKey(p => new { p.EventId, p.PhotoId });
        photo.HasOne<SocialEvent>().WithMany().HasForeignKey(p => p.EventId).OnDelete(DeleteBehavior.Cascade);

        var invitation = modelBuilder.Entity<EventInvitation>();
        invitation.ToTable("event_invitations");
        invitation.HasKey(i => new { i.EventId, i.InviteeId });
        invitation.Property(i => i.InviteeId).HasMaxLength(SocialEvent.UserIdMaxLength);
        invitation.Property(i => i.InviterId).HasMaxLength(SocialEvent.UserIdMaxLength);
        invitation.Property(i => i.Source).HasConversion<string>().HasMaxLength(EnumMaxLength);
        // "Invitations received", newest first.
        invitation.HasIndex(i => new { i.InviteeId, i.CreatedAt });
        invitation.HasIndex(i => i.InviterId);
        invitation.HasOne<SocialEvent>().WithMany().HasForeignKey(i => i.EventId).OnDelete(DeleteBehavior.Cascade);

        var response = modelBuilder.Entity<EventResponse>();
        response.ToTable("event_responses");
        response.HasKey(r => new { r.EventId, r.UserId });
        response.Property(r => r.UserId).HasMaxLength(SocialEvent.UserIdMaxLength);
        response.Property(r => r.Answer).HasConversion<string>().HasMaxLength(EnumMaxLength);
        response.HasIndex(r => r.UserId);
        response.HasOne<SocialEvent>().WithMany().HasForeignKey(r => r.EventId).OnDelete(DeleteBehavior.Cascade);

        var comment = modelBuilder.Entity<EventComment>();
        comment.ToTable("event_comments");
        comment.HasKey(c => c.Id);
        comment.Property(c => c.AuthorId).HasMaxLength(SocialEvent.UserIdMaxLength);
        comment.Property(c => c.Text).HasMaxLength(EventComment.TextMaxLength);
        comment.HasIndex(c => new { c.EventId, c.CreatedAt });
        comment.HasIndex(c => c.AuthorId);
        comment.HasOne<SocialEvent>().WithMany().HasForeignKey(c => c.EventId).OnDelete(DeleteBehavior.Cascade);

        var seen = modelBuilder.Entity<PoolEventSeen>();
        seen.ToTable("pool_event_seen");
        seen.HasKey(s => new { s.UserId, s.EventId });
        seen.Property(s => s.UserId).HasMaxLength(SocialEvent.UserIdMaxLength);
        seen.HasIndex(s => s.EventId);
        seen.HasOne<SocialEvent>().WithMany().HasForeignKey(s => s.EventId).OnDelete(DeleteBehavior.Cascade);
    }
}
