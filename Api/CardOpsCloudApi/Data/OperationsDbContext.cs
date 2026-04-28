using CardOpsCloudApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CardOpsCloudApi.Data;

public class OperationsDbContext : DbContext
{
    public OperationsDbContext(DbContextOptions<OperationsDbContext> options) : base(options)
    {
    }

    public DbSet<OperationEntity> Operations => Set<OperationEntity>();
    public DbSet<OperationEventEntity> OperationEvents => Set<OperationEventEntity>();
    public DbSet<AgentEntity> Agents => Set<AgentEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OperationEntity>(entity =>
        {
            entity.ToTable("operations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RequestId).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.RequestId).IsUnique();
            entity.Property(x => x.Room).HasMaxLength(80);
            entity.Property(x => x.ResultMessage).HasMaxLength(1000);
            entity.Property(x => x.CardSnr).HasMaxLength(80);
            entity.Property(x => x.HotelId).HasMaxLength(80);
            entity.Property(x => x.AgentId).HasMaxLength(120);
            entity.HasIndex(x => new { x.Status, x.CreatedAtUtc });
        });

        modelBuilder.Entity<OperationEventEntity>(entity =>
        {
            entity.ToTable("operation_events");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EventMessage).HasMaxLength(1000).IsRequired();
            entity.HasIndex(x => new { x.OperationId, x.CreatedAtUtc });
        });

        modelBuilder.Entity<AgentEntity>(entity =>
        {
            entity.ToTable("agents");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(120);
            entity.Property(x => x.HotelId).HasMaxLength(80).IsRequired();
            entity.Property(x => x.MachineName).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => new { x.HotelId, x.LastHeartbeatUtc });
        });
    }
}
