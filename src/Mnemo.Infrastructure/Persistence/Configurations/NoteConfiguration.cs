using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mnemo.Domain.Notes;

namespace Mnemo.Infrastructure.Persistence.Configurations;

public class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.Property(note => note.Title).IsRequired();
        builder.Property(note => note.RelativePath).IsRequired();
        builder.Property(note => note.ContentHash).IsRequired();
        // The relative path starts with the subject folder, so it is unique across subjects.
        builder.HasIndex(note => note.RelativePath).IsUnique();

        builder.HasMany(note => note.Chunks)
            .WithOne(chunk => chunk.Note)
            .HasForeignKey(chunk => chunk.NoteId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(note => note.Chunks).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
