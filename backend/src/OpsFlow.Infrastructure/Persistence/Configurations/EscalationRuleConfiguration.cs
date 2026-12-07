using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class EscalationRuleConfiguration : IEntityTypeConfiguration<EscalationRule>
{
    public void Configure(EntityTypeBuilder<EscalationRule> builder)
    {
        builder.ToTable("EscalationRules");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ActionType).IsRequired().HasMaxLength(50);
        builder.Property(x => x.NotifyRoleName).IsRequired().HasMaxLength(80);

        builder.HasIndex(x => new { x.SLAPolicyId, x.ThresholdPercent }).IsUnique();

        builder.HasOne(x => x.SLAPolicy)
            .WithMany(p => p.EscalationRules)
            .HasForeignKey(x => x.SLAPolicyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
