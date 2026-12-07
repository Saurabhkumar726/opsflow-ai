using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class TicketSLAConfiguration : IEntityTypeConfiguration<TicketSLA>
{
    public void Configure(EntityTypeBuilder<TicketSLA> builder)
    {
        builder.ToTable("TicketSLAs");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.TicketId).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.IsBreached, x.ResolutionDueAtUtc });

        builder.HasOne(x => x.Ticket)
            .WithMany()
            .HasForeignKey(x => x.TicketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SLAPolicy)
            .WithMany()
            .HasForeignKey(x => x.SLAPolicyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
