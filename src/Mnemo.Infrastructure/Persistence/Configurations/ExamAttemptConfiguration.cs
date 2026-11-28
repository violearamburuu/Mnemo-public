using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mnemo.Domain.Exams;
using Mnemo.Domain.Notes;
using Mnemo.Domain.Subjects;

namespace Mnemo.Infrastructure.Persistence.Configurations;

public class ExamAttemptConfiguration : IEntityTypeConfiguration<ExamAttempt>
{
    public void Configure(EntityTypeBuilder<ExamAttempt> builder)
    {
        builder.Property(attempt => attempt.Question).IsRequired();
        builder.Property(attempt => attempt.QuestionType).HasConversion<string>();
        builder.Property(attempt => attempt.Verdict).HasConversion<string>();
        builder.HasIndex(attempt => new { attempt.SubjectId, attempt.AnsweredAt });

        builder.HasOne<Subject>()
            .WithMany()
            .HasForeignKey(attempt => attempt.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // Re-importing a note replaces its chunks; the attempt keeps its text copy of the source.
        builder.HasOne<Chunk>()
            .WithMany()
            .HasForeignKey(attempt => attempt.SourceChunkId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
