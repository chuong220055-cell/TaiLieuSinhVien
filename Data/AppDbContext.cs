using EduShareMvc.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduShareMvc.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Faculty> Faculties => Set<Faculty>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DownloadLog> DownloadLogs => Set<DownloadLog>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Rating> Ratings => Set<Rating>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Rating>()
            .HasIndex(r => new { r.DocumentId, r.UserId })
            .IsUnique();

        modelBuilder.Entity<Document>()
            .HasOne(d => d.User).WithMany().HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Comment>()
            .HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Rating>()
            .HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public static class DbInitializer
{
    public static void SeedPasswords(AppDbContext db)
    {
        if (!db.Database.CanConnect()) return;

        var hasher = new PasswordHasher<User>();
        var users = db.Users.Where(u => u.PasswordHash == "SEED_ADMIN" || u.PasswordHash == "SEED_STUDENT").ToList();
        foreach (var u in users)
        {
            var raw = u.PasswordHash == "SEED_ADMIN" ? "Admin@123" : "Student@123";
            u.PasswordHash = hasher.HashPassword(u, raw);
        }
        if (users.Count > 0) db.SaveChanges();
    }
}
