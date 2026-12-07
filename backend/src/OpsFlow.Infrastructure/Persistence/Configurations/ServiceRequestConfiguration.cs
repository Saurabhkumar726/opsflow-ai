using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class ServiceRequestConfiguration : IEntityTypeConfiguration<ServiceRequest>
{
    public void Configure(EntityTypeBuilder<ServiceRequest> builder)
    {
        builder.ToTable("ServiceRequests");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ApprovalStatus).IsRequired().HasMaxLength(30);
        builder.Property(x => x.FulfillmentNotes).HasMaxLength(2000);

        builder.HasIndex(x => x.TicketId).IsUnique();

        builder.HasOne(x => x.Ticket)
            .WithOne(t => t.ServiceRequestDetails)
            .HasForeignKey<ServiceRequest>(x => x.TicketId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ServiceItem)
            .WithMany()
            .HasForeignKey(x => x.ServiceItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
