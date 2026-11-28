using Mnemo.Application.Exams;
using Mnemo.Domain.Exams;

namespace Mnemo.Infrastructure.Persistence;

public sealed class EfExamAttemptStore(MnemoDbContext context) : IExamAttemptStore
{
    public async Task SaveAsync(IReadOnlyList<ExamAttempt> attempts, CancellationToken cancellationToken = default)
    {
        context.ExamAttempts.AddRange(attempts);
        await context.SaveChangesAsync(cancellationToken);
    }
}
