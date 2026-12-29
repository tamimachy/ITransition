using Microsoft.EntityFrameworkCore;
using Task5.Models;

namespace Task5.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string EmailIndex = "IX_Users_Email";

    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<AppUser>().Property(u => u.Name).HasMaxLength(100);
        builder.Entity<AppUser>().Property(u => u.Email).HasMaxLength(256);
        builder.Entity<AppUser>().HasIndex(u => u.Email).IsUnique().HasDatabaseName(EmailIndex);
                builder.Entity<AppUser>().Property(u => u.JobTitle).HasMaxLength(100);
        builder.Entity<UserActivity>().ToTable("UserActivities").HasKey(a => new { a.UserId, a.Day });
        builder.Entity<AppUser>().HasMany(u => u.Activities).WithOne()
            .HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}