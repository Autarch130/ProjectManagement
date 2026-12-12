using Microsoft.EntityFrameworkCore;

namespace ProjectManagement;

public class AppDbContext : DbContext
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseNpgsql(
            "Host=localhost;Port=5432;Database=projectdb;Username=postgres;Password=duhurensohn");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(e =>
        {
            e.Property(p => p.Name).IsRequired().HasMaxLength(150);
            e.Property(p => p.Description).IsRequired().HasMaxLength(2000);
            e.Property(p => p.Budget).HasPrecision(18, 2);
            e.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);

            e.ToTable(t => t.HasCheckConstraint(
                "CK_Project_EndDate_After_StartDate",
                "\"EndDate\" IS NULL OR \"EndDate\" > \"StartDate\""));

            e.HasOne(p => p.Manager)
             .WithMany(emp => emp.ManagedProjects)
             .HasForeignKey(p => p.ManagerId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasMany(p => p.Tasks)
             .WithOne(t => t.Project)
             .HasForeignKey(t => t.ProjectId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Employee>(e =>
        {
            e.Property(emp => emp.FullName).IsRequired().HasMaxLength(150);
            e.Property(emp => emp.Email).IsRequired().HasMaxLength(150);
            e.Property(emp => emp.Position).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(emp => emp.Email).IsUnique();
        });

        modelBuilder.Entity<TaskItem>(e =>
        {
            e.ToTable("Tasks");

            e.Property(t => t.Title).IsRequired().HasMaxLength(200);
            e.Property(t => t.Description).IsRequired().HasMaxLength(4000);
            e.Property(t => t.EstimatedHours).HasPrecision(10, 2);
            e.Property(t => t.ActualHours).HasPrecision(10, 2);
            e.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.CreatedDate).HasDefaultValueSql("now()");

            e.HasIndex(t => new { t.ProjectId, t.Priority });
            e.HasIndex(t => t.Status);

            e.HasOne(t => t.AssignedTo)
             .WithMany(emp => emp.AssignedTasks)
             .HasForeignKey(t => t.AssignedToId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
