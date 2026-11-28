using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mnemo.Domain.Cards;
using Mnemo.Domain.Notes;
using Mnemo.Domain.Subjects;

namespace Mnemo.Infrastructure.Persistence.Configurations;

public class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.Property(card => card.Front).IsRequired().HasMaxLength(Card.MaxFrontLength);
        builder.Property(card => card.Back).IsRequired().HasMaxLength(Card.MaxBackLength);
        builder.HasIndex(card => new { card.SubjectId, card.SourceNoteId });

        builder.HasOne<Subject>()
            .WithMany()
            .HasForeignKey(card => card.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // Cards outlive edits to the notes: they keep their text copy of the source.
        builder.HasOne<Note>()
            .WithMany()
            .HasForeignKey(card => card.SourceNoteId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<Chunk>()
            .WithMany()
            .HasForeignKey(card => card.SourceChunkId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
