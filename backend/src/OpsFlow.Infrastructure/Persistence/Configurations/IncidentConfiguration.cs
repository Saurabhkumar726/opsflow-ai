using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable("Incidents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Impact).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Urgency).IsRequired().HasMaxLength(30);
        builder.Property(x => x.AffectedService).HasMaxLength(200);
        builder.Property(x => x.RootCause).HasMaxLength(2000);
        builder.Property(x => x.ResolutionSummary).HasMaxLength(2000);

        builder.HasIndex(x => x.TicketId).IsUnique();

        builder.HasOne(x => x.Ticket)
            .WithOne(t => t.IncidentDetails)
            .HasForeignKey<Incident>(x => x.TicketId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
