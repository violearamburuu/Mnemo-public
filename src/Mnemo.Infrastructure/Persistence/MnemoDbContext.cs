using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Mnemo.Domain.Cards;
using Mnemo.Domain.Exams;
using Mnemo.Domain.Notes;
using Mnemo.Domain.Subjects;

namespace Mnemo.Infrastructure.Persistence;

public class MnemoDbContext(DbContextOptions<MnemoDbContext> options) : DbContext(options)
{
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Chunk> Chunks => Set<Chunk>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<CardReview> CardReviews => Set<CardReview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MnemoDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite can't sort or compare DateTimeOffset stored as text; store it as a number instead.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }
}
