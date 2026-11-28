using Mnemo.Domain.Exams;

namespace Mnemo.Application.Exams;

public interface IExamAttemptStore
{
    Task SaveAsync(IReadOnlyList<ExamAttempt> attempts, CancellationToken cancellationToken = default);
}
