using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class SLAEventConfiguration : IEntityTypeConfiguration<SLAEvent>
{
    public void Configure(EntityTypeBuilder<SLAEvent> builder)
    {
        builder.ToTable("SLAEvents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EventType).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasIndex(x => new { x.OrganizationId, x.TicketId, x.CreatedAt });

        builder.HasOne(x => x.TicketSLA)
            .WithMany(s => s.Events)
            .HasForeignKey(x => x.TicketSLAId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
