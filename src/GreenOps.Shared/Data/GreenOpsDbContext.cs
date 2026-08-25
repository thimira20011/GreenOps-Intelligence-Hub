using GreenOps.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace GreenOps.Shared.Data;

public class GreenOpsDbContext(DbContextOptions<GreenOpsDbContext> options) : DbContext(options)
{
    public DbSet<ResourceMetric> ResourceMetrics => Set<ResourceMetric>();
    public DbSet<SciScore> SciScores => Set<SciScore>();
    public DbSet<CodeIssue> CodeIssues => Set<CodeIssue>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ResourceMetric>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.ObservedAt);
            e.HasIndex(x => x.ResourceId);
        });

        modelBuilder.Entity<SciScore>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CalculatedAt);
            e.HasIndex(x => x.ResourceId);
        });

        modelBuilder.Entity<CodeIssue>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.DetectedAt);
            e.HasIndex(x => x.RuleId);
        });
    }
}
