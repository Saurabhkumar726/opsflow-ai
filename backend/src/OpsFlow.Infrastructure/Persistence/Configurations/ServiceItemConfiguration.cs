using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class ServiceItemConfiguration : IEntityTypeConfiguration<ServiceItem>
{
    public void Configure(EntityTypeBuilder<ServiceItem> builder)
    {
        builder.ToTable("ServiceItems");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(60);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.DefaultPriority).IsRequired().HasMaxLength(30);

        builder.HasIndex(x => new { x.OrganizationId, x.Code }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.ServiceCatalogId, x.IsActive });

        builder.HasOne(x => x.ServiceCatalog)
            .WithMany(c => c.Items)
            .HasForeignKey(x => x.ServiceCatalogId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.OwnerTeam)
            .WithMany()
            .HasForeignKey(x => x.OwnerTeamId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
