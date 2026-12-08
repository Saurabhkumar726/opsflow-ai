using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class AiExecutionLogConfiguration : IEntityTypeConfiguration<AiExecutionLog>
{
    public void Configure(EntityTypeBuilder<AiExecutionLog> builder)
    {
        builder.ToTable("AiExecutionLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Feature).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Provider).IsRequired().HasMaxLength(80);
        builder.Property(x => x.GuardrailStatus).IsRequired().HasMaxLength(30);
        builder.Property(x => x.GuardrailReason).HasMaxLength(300);
        builder.Property(x => x.Outcome).IsRequired().HasMaxLength(30);

        builder.HasIndex(x => new { x.OrganizationId, x.CreatedAt });
        builder.HasIndex(x => new { x.OrganizationId, x.Feature });
    }
}
