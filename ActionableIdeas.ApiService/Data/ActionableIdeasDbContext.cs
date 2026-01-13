using Microsoft.EntityFrameworkCore;
using ActionableIdeas.ApiService.Models;

namespace ActionableIdeas.ApiService.Data
{
    /// <summary>
    /// Entity Framework Core DbContext for ActionableIdeas database.
    /// Manages data access for CaptureItem, InboxLog, and domain entities (People, Projects, Ideas, Admin).
    /// </summary>
    public class ActionableIdeasDbContext : DbContext
    {
        public ActionableIdeasDbContext(DbContextOptions<ActionableIdeasDbContext> options)
            : base(options)
        {
        }

        // Core logging and processing tables
        public DbSet<CaptureItem> CaptureItems { get; set; } = null!;
        public DbSet<InboxLog> InboxLogs { get; set; } = null!;

        // Domain entity tables
        public DbSet<Person> People { get; set; } = null!;
        public DbSet<Project> Projects { get; set; } = null!;
        public DbSet<Idea> Ideas { get; set; } = null!;
        public DbSet<AdminItem> AdminItems { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // CaptureItem configuration
            modelBuilder.Entity<CaptureItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.RawContent).IsRequired().HasMaxLength(5000);
                entity.Property(e => e.ClientMessageId).IsRequired().HasMaxLength(200);
                entity.HasIndex(e => e.ClientMessageId).IsUnique();
                entity.Property(e => e.ClassifiedCategory).HasMaxLength(100);
                entity.Property(e => e.ProcessingError).HasMaxLength(1000);
                entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Pending");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            // InboxLog configuration
            modelBuilder.Entity<InboxLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.CaptureItemId).IsRequired();
                entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Details).HasMaxLength(2000);
                entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Active");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            // Person configuration
            modelBuilder.Entity<Person>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Active");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            // Project configuration
            modelBuilder.Entity<Project>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Title).IsRequired().HasMaxLength(300);
                entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Active");
                entity.Property(e => e.NextAction).HasMaxLength(500);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            // Idea configuration
            modelBuilder.Entity<Idea>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Description).HasMaxLength(3000);
                entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("New");
                entity.Property(e => e.Tags).HasMaxLength(500);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            // AdminItem configuration
            modelBuilder.Entity<AdminItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.Title).IsRequired().HasMaxLength(300);
                entity.Property(e => e.Category).HasMaxLength(100);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Active");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            });
        }
    }
}
