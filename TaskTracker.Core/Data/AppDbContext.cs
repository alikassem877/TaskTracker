
using Microsoft.EntityFrameworkCore;
using TaskTracker.Models;

namespace TaskTracker.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasKey(task => task.Id);

            entity.HasIndex(task => new { task.UserId, task.IsDone });
            entity.HasIndex(task => task.ProjectId);

            entity.Property(task => task.Title)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(task => task.Priority)
                .HasConversion<string>();

            entity.HasOne<Project>()
                .WithMany(project => project.Tasks)
                .HasForeignKey(task => task.ProjectId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);

            entity.Property(user => user.Email)
                .IsRequired();

            entity.HasIndex(user => user.Email)
                .IsUnique();

            entity.Property(user => user.PasswordHash)
                .IsRequired();

            entity.Property(user => user.Role)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("User");

           entity.HasMany(user => user.Tasks)
    .WithOne()
    .HasForeignKey(task => task.UserId)
    .IsRequired()
    .OnDelete(
        Database.IsSqlServer()
            ? DeleteBehavior.NoAction
            : DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(project => project.Id);

            entity.Property(project => project.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasIndex(project => new
            {
                project.UserId,
                project.Name
            })
                .IsUnique();

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(project => project.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
