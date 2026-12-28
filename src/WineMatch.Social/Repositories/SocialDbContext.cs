using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using WineMatch.Social.Models;

namespace WineMatch.Social.Repositories;

/// <summary>Schema <c>social</c> of the application database: only this service writes it.</summary>
public sealed class SocialDbContext : DbContext
{
    public const string Schema = "social";

    private const int EnumMaxLength = 16;
    private const int CountryCodeLength = 2;

    public DbSet<Post> Posts
    {
        get
        {
            return Set<Post>();
        }
    }

    public DbSet<PostTag> Tags
    {
        get
        {
            return Set<PostTag>();
        }
    }

    public DbSet<PostLike> Likes
    {
        get
        {
            return Set<PostLike>();
        }
    }

    public DbSet<PostComment> Comments
    {
        get
        {
            return Set<PostComment>();
        }
    }

    public SocialDbContext(DbContextOptions<SocialDbContext> options) : base(options)
    {
    }

    public static void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql)
    {
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Schema);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        var post = modelBuilder.Entity<Post>();
        post.ToTable("posts");
        post.HasKey(p => p.Id);
        post.Ignore(p => p.Place);
        post.Property(p => p.AuthorId).HasMaxLength(Post.UserIdMaxLength);
        post.Property(p => p.DrinkCategory).HasConversion<string>().HasMaxLength(EnumMaxLength);
        post.Property(p => p.DrinkName).HasMaxLength(Post.NameMaxLength);
        post.Property(p => p.DrinkProducer).HasMaxLength(Post.NameMaxLength);
        post.Property(p => p.Text).HasMaxLength(Post.TextMaxLength);
        post.Property(p => p.PlaceId).HasMaxLength(Post.PlaceIdMaxLength);
        post.Property(p => p.PlaceName).HasMaxLength(Post.NameMaxLength);
        post.Property(p => p.PlaceCity).HasMaxLength(Post.NameMaxLength);
        post.Property(p => p.PlaceCountryCode).HasMaxLength(CountryCodeLength);
        // A profile's posts and the feed, newest first (keyset on the creation time and the id).
        post.HasIndex(p => new { p.AuthorId, p.CreatedAt, p.Id });

        var tag = modelBuilder.Entity<PostTag>();
        tag.ToTable("post_tags");
        tag.HasKey(t => new { t.PostId, t.UserId });
        tag.Property(t => t.UserId).HasMaxLength(Post.UserIdMaxLength);
        // The posts a user is tagged in (feed and user data deletion).
        tag.HasIndex(t => t.UserId);
        tag.HasOne<Post>().WithMany().HasForeignKey(t => t.PostId).OnDelete(DeleteBehavior.Cascade);

        var like = modelBuilder.Entity<PostLike>();
        like.ToTable("post_likes");
        like.HasKey(l => new { l.PostId, l.UserId });
        like.Property(l => l.UserId).HasMaxLength(Post.UserIdMaxLength);
        like.HasIndex(l => l.UserId);
        like.HasOne<Post>().WithMany().HasForeignKey(l => l.PostId).OnDelete(DeleteBehavior.Cascade);

        var comment = modelBuilder.Entity<PostComment>();
        comment.ToTable("post_comments");
        comment.HasKey(c => c.Id);
        comment.Property(c => c.AuthorId).HasMaxLength(Post.UserIdMaxLength);
        comment.Property(c => c.Text).HasMaxLength(PostComment.TextMaxLength);
        comment.HasIndex(c => new { c.PostId, c.CreatedAt });
        comment.HasIndex(c => c.AuthorId);
        comment.HasOne<Post>().WithMany().HasForeignKey(c => c.PostId).OnDelete(DeleteBehavior.Cascade);
    }
}
