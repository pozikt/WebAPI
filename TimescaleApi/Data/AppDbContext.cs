using Microsoft.EntityFrameworkCore;
using TimescaleApi.Models.Entities;

namespace TimescaleApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<ValueRecord> Values => Set<ValueRecord>();
    public DbSet<Result> Results => Set<Result>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ValueRecord>(entity =>
        {
            entity.ToTable("Values");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).HasMaxLength(512).IsRequired();
            entity.Property(e => e.Date).IsRequired();
            entity.Property(e => e.ExecutionTime).IsRequired();
            entity.Property(e => e.Value).IsRequired();
            entity.HasIndex(e => e.FileName);
            entity.HasIndex(e => new { e.FileName, e.Date });
        });

        modelBuilder.Entity<Result>(entity =>
        {
            entity.ToTable("Results");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).HasMaxLength(512).IsRequired();
            entity.HasIndex(e => e.FileName).IsUnique();
            entity.HasIndex(e => e.FirstOperationDate);
            entity.HasIndex(e => e.AverageValue);
            entity.HasIndex(e => e.AverageExecutionTime);
        });
    }
}
