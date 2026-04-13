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
            .OnDelete(DeleteBehavior.Cascade);

        // Bug -> Comments
        modelBuilder.Entity<Comment>()
            .HasOne(c => c.Bug)
            .WithMany(b => b.Comments)
            .HasForeignKey(c => c.BugId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
