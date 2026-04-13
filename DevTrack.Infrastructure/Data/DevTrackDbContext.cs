using DevTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DevTrack.Infrastructure.Data;

public class DevTrackDbContext : DbContext
{
    public DevTrackDbContext(DbContextOptions<DevTrackDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Role> Roles { get; set; } = null!;
    public DbSet<Project> Projects { get; set; } = null!;
    public DbSet<Bug> Bugs { get; set; } = null!;
    public DbSet<Comment> Comments { get; set; } = null!;
    public DbSet<ActivityLog> ActivityLogs { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<User>().Property(u => u.Email).HasMaxLength(254);
        modelBuilder.Entity<User>().Property(u => u.Name).HasMaxLength(100);
        modelBuilder.Entity<User>().Property(u => u.SessionId).IsConcurrencyToken();
        modelBuilder.Entity<Role>().HasIndex(r => r.Name).IsUnique();
        modelBuilder.Entity<Role>().HasData(
            new { Id = 1, Name = "Admin" }, new { Id = 2, Name = "Developer" }, new { Id = 3, Name = "Tester" });
        modelBuilder.Entity<Project>().HasIndex(p => p.Name).IsUnique();
        modelBuilder.Entity<Project>().Property(p => p.Name).HasMaxLength(150);
        modelBuilder.Entity<Project>().Property(p => p.Description).HasMaxLength(4000);
        modelBuilder.Entity<Bug>().Property(b => b.Title).HasMaxLength(180);
        modelBuilder.Entity<Bug>().Property(b => b.Description).HasMaxLength(4000);
        modelBuilder.Entity<Bug>().Property<byte[]>("Version").IsRowVersion();
        modelBuilder.Entity<Comment>().Property(c => c.Text).HasMaxLength(2000);
        modelBuilder.Entity<ActivityLog>().HasIndex(a => new { a.EntityName, a.EntityId });
        modelBuilder.Entity<ActivityLog>().HasIndex(a => a.RecipientId);

        // Many-to-Many User <-> Role
        modelBuilder.Entity<User>()
            .HasMany(u => u.Roles)
            .WithMany(r => r.Users)
            .UsingEntity(j => j.ToTable("UserRoles"));

        // One-to-Many User -> Bug (Reporter)
        modelBuilder.Entity<Bug>()
            .HasOne(b => b.CreatedBy)
            .WithMany(u => u.ReportedBugs)
            .HasForeignKey(b => b.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // One-to-Many User -> Bug (Assignee)
        modelBuilder.Entity<Bug>()
            .HasOne(b => b.AssignedTo)
            .WithMany(u => u.AssignedBugs)
            .HasForeignKey(b => b.AssignedToId)
            .OnDelete(DeleteBehavior.SetNull);

        // Project -> Bugs
        modelBuilder.Entity<Bug>()
            .HasOne(b => b.Project)
            .WithMany(p => p.Bugs)
            .HasForeignKey(b => b.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bug -> Comments
        modelBuilder.Entity<Comment>()
            .HasOne(c => c.Bug)
            .WithMany(b => b.Comments)
            .HasForeignKey(c => c.BugId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
