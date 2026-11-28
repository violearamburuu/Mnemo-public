using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mnemo.Domain.Subjects;

namespace Mnemo.Infrastructure.Persistence.Configurations;

public class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.Property(subject => subject.Name).IsRequired();
        builder.Property(subject => subject.FolderName).IsRequired();
        builder.HasIndex(subject => subject.FolderName).IsUnique();

        builder.HasMany(subject => subject.Notes)
            .WithOne(note => note.Subject)
            .HasForeignKey(note => note.SubjectId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(subject => subject.Notes).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
