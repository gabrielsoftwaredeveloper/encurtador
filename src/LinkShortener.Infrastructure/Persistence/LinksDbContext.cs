using LinkShortener.Application.Links;
using Microsoft.EntityFrameworkCore;

namespace LinkShortener.Infrastructure.Persistence;

public sealed class LinksDbContext(DbContextOptions<LinksDbContext> options)
    : DbContext(options)
{
    public DbSet<ShortLink> ShortLinks => Set<ShortLink>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var link = modelBuilder.Entity<ShortLink>();

        link.ToTable("ShortLinks");
        link.HasKey(shortLink => shortLink.Id);
        link.Property(shortLink => shortLink.Id).ValueGeneratedNever();
        link.Property(shortLink => shortLink.Code).HasMaxLength(20).IsRequired();
        link.Property(shortLink => shortLink.NormalizedCode).HasMaxLength(20).IsRequired();
        link.HasIndex(shortLink => shortLink.NormalizedCode).IsUnique();
        link.Property(shortLink => shortLink.DestinationUrl).HasMaxLength(2048).IsRequired();
        link.Property(shortLink => shortLink.ExpiresAtUtc);
        link.Property(shortLink => shortLink.AccessCount).IsRequired().HasDefaultValue(0L);
    }
}
