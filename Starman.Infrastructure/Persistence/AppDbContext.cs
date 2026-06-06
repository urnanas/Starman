using Microsoft.EntityFrameworkCore;
using Starman.Domain;

namespace Starman.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<Sighting> Sightings { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.Property(u => u.Name).IsRequired().HasMaxLength(100);
            e.Property(u => u.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<Sighting>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.BodyName).IsRequired().HasMaxLength(50);
            e.Property(s => s.CardinalDirection).IsRequired().HasMaxLength(20);
            e.Property(s => s.Message).IsRequired().HasMaxLength(300);
            e.Property(s => s.ObservationDate).HasColumnType("timestamp without time zone");
            e.Property(s => s.SeenAt).HasColumnType("timestamp without time zone");
            e.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => s.UserId);
        });
    }
}
