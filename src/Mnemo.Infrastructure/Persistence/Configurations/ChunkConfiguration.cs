using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mnemo.Domain.Notes;

namespace Mnemo.Infrastructure.Persistence.Configurations;

public class ChunkConfiguration : IEntityTypeConfiguration<Chunk>
{
    public void Configure(EntityTypeBuilder<Chunk> builder)
    {
        builder.Property(chunk => chunk.HeadingPath)
            .HasConversion(path => path.ToString(), value => HeadingPath.Parse(value))
            .IsRequired();
        builder.Property(chunk => chunk.Text).IsRequired();
        builder.HasIndex(chunk => new { chunk.NoteId, chunk.Order }).IsUnique();
    }
}
