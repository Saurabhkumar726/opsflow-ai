using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Message).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.Type).IsRequired().HasMaxLength(50);
        builder.Property(x => x.EntityType).HasMaxLength(60);
        builder.Property(x => x.EntityId).HasMaxLength(64);

        builder.HasIndex(x => new { x.OrganizationId, x.UserId, x.IsRead, x.CreatedAt });
    }
}
