using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class DynamicFormDefinitionConfiguration : IEntityTypeConfiguration<DynamicFormDefinition>
{
    public void Configure(EntityTypeBuilder<DynamicFormDefinition> builder)
    {
        builder.ToTable("DynamicFormDefinitions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SchemaJson).IsRequired();

        builder.HasIndex(x => new { x.ServiceItemId, x.Version }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.ServiceItemId, x.IsActive });

        builder.HasOne(x => x.ServiceItem)
            .WithMany(i => i.FormDefinitions)
            .HasForeignKey(x => x.ServiceItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
