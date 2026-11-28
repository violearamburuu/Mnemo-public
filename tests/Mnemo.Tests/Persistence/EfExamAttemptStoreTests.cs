using Mnemo.Domain.Exams;
using Mnemo.Domain.Subjects;
using Mnemo.Infrastructure.Persistence;

namespace Mnemo.Tests.Persistence;

public sealed class EfExamAttemptStoreTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Save_PersistsAllAttempts()
    {
        int subjectId;
        using (var context = _database.CreateContext())
        {
            var subject = new Subject("Machine Learning", "Machine Learning");
            context.Subjects.Add(subject);
            context.SaveChanges();
            subjectId = subject.Id;
        }

        var attempts = new[]
        {
            new ExamAttempt(subjectId, null, "Nota", "Sección", QuestionType.MultipleChoice, "¿P1?", "A", 100,
                AnswerVerdict.Correct, "¡Correcto!", DateTimeOffset.UnixEpoch),
            new ExamAttempt(subjectId, null, "Nota", "Sección", QuestionType.Open, "¿P2?", "Algo", 40,
                AnswerVerdict.Partial, "Casi.\nFaltó: más.", DateTimeOffset.UnixEpoch),
        };

        await new EfExamAttemptStore(_database.CreateContext()).SaveAsync(attempts);

        using var verify = _database.CreateContext();
        Assert.Equal([AnswerVerdict.Correct, AnswerVerdict.Partial],
            verify.ExamAttempts.OrderBy(a => a.Id).Select(a => a.Verdict).ToList());
    }
}
