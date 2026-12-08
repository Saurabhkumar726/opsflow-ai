using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class DocumentChunkConfiguration : IEntityTypeConfiguration<DocumentChunk>
{
    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.ToTable("DocumentChunks");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SourceType).IsRequired().HasMaxLength(30);
        builder.Property(x => x.SourceTitle).IsRequired().HasMaxLength(260);
        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.EmbeddingJson).IsRequired();

        builder.HasIndex(x => new { x.OrganizationId, x.SourceType, x.SourceId });
    }
}
