using Mnemo.Application.Llm;
using Mnemo.Domain.Exams;

namespace Mnemo.Application.Exams;

/// <summary>
/// Grades an answered exam and stores one <see cref="ExamAttempt"/> per question.
/// Multiple choice is graded here, without the model (free and exact). Open answers are graded
/// together in one LLM call; empty answers are not sent at all. Nothing is stored if grading fails,
/// so the student can retry with the same answers.
/// </summary>
public sealed class ExamGrader(
    StructuredLlmCaller llm,
    IExamAttemptStore store,
    LlmOptions options,
    TimeProvider timeProvider)
{
    public const int MaxAnswerLength = 4000;

    /// <exception cref="ArgumentException">An answer is longer than <see cref="MaxAnswerLength"/>.</exception>
    /// <exception cref="LlmException">Grading the open answers failed.</exception>
    public async Task<ExamResult> GradeAsync(Exam exam, IReadOnlyList<ExamAnswer> answers, CancellationToken cancellationToken = default)
    {
        var answersByNumber = answers
            .GroupBy(answer => answer.QuestionNumber)
            .ToDictionary(group => group.Key, group => group.Last());
        if (answers.Any(answer => answer.Text?.Length > MaxAnswerLength))
        {
            throw new ArgumentException($"An answer is longer than {MaxAnswerLength} characters.", nameof(answers));
        }

        var openToGrade = exam.Questions
            .Where(question => question.Type == QuestionType.Open)
            .Select(question => (Question: question, Answer: AnswerText(answersByNumber, question)))
            .Where(pair => pair.Answer.Length > 0)
            .ToList();
        var openGrades = await GradeOpenAnswersAsync(openToGrade, cancellationToken);

        var results = exam.Questions
            .Select(question => question.Type == QuestionType.MultipleChoice
                ? GradeMultipleChoice(question, answersByNumber.GetValueOrDefault(question.Number)?.SelectedOption)
                : GradeOpen(question, AnswerText(answersByNumber, question), openGrades))
            .ToList();

        await store.SaveAsync(results.Select(result => ToAttempt(exam.SubjectId, result)).ToList(), cancellationToken);
        return new ExamResult(results);
    }

    private static string AnswerText(Dictionary<int, ExamAnswer> answers, ExamQuestion question) =>
        answers.GetValueOrDefault(question.Number)?.Text?.Trim() ?? string.Empty;

    private static QuestionResult GradeMultipleChoice(ExamQuestion question, int? selected)
    {
        var correctText = question.Options[question.CorrectOptionIndex!.Value];
        if (selected is null || selected < 0 || selected >= question.Options.Count)
        {
            return new QuestionResult(question, string.Empty, ExamAttempt.MinScore, AnswerVerdict.Incorrect,
                $"No elegiste ninguna opción. La correcta era «{correctText}». {question.ExpectedAnswer}", string.Empty);
        }

        var chosenText = question.Options[selected.Value];
        return selected == question.CorrectOptionIndex
            ? new QuestionResult(question, chosenText, ExamAttempt.MaxScore, AnswerVerdict.Correct,
                $"¡Correcto! {question.ExpectedAnswer}", string.Empty)
            : new QuestionResult(question, chosenText, ExamAttempt.MinScore, AnswerVerdict.Incorrect,
                $"La correcta era «{correctText}». {question.ExpectedAnswer}", string.Empty);
    }

    private static QuestionResult GradeOpen(ExamQuestion question, string answer, IReadOnlyDictionary<int, OpenGrade> grades)
    {
        if (answer.Length == 0)
        {
            return new QuestionResult(question, string.Empty, ExamAttempt.MinScore, AnswerVerdict.Incorrect,
                "No respondiste esta pregunta.", question.ExpectedAnswer);
        }

        var grade = grades[question.Number];
        var score = GradingScale.Clamp((int)Math.Round(grade.Score));
        return new QuestionResult(question, answer, score, GradingScale.VerdictFor(score),
            grade.Feedback!.Trim(), grade.Missing?.Trim() ?? string.Empty);
    }

    private async Task<IReadOnlyDictionary<int, OpenGrade>> GradeOpenAnswersAsync(
        IReadOnlyList<(ExamQuestion Question, string Answer)> answers, CancellationToken cancellationToken)
    {
        if (answers.Count == 0)
        {
            return new Dictionary<int, OpenGrade>();
        }

        var expectedNumbers = answers.Select(pair => pair.Question.Number).Order().ToList();
        var request = new LlmRequest(options.ExamModel, ExamPromptBuilder.GradingSystemPrompt,
            ExamPromptBuilder.BuildGradingPrompt(answers));
        var reply = await llm.CompleteJsonAsync<GradingReply>(request, r => Validate(r, expectedNumbers), cancellationToken);
        return reply.Grades!.ToDictionary(grade => grade.Number);
    }

    private static IReadOnlyList<string> Validate(GradingReply reply, IReadOnlyList<int> expectedNumbers)
    {
        var numbers = reply.Grades?.Select(grade => grade.Number).Order().ToList() ?? [];
        if (!numbers.SequenceEqual(expectedNumbers))
        {
            return [$"\"grades\" must have exactly one grade for each of questions {string.Join(", ", expectedNumbers)}."];
        }

        return reply.Grades!
            .Where(grade => string.IsNullOrWhiteSpace(grade.Feedback))
            .Select(grade => $"Grade {grade.Number} needs \"feedback\".")
            .ToList();
    }

    private ExamAttempt ToAttempt(int subjectId, QuestionResult result)
    {
        var source = result.Question.Source;
        var feedback = result.Missing.Length == 0 ? result.Feedback : $"{result.Feedback}\nFaltó: {result.Missing}";
        return new ExamAttempt(subjectId, source.ChunkId, source.NoteTitle, source.HeadingPath.ToString(),
            result.Question.Type, result.Question.Text, result.UserAnswer, result.Score, result.Verdict,
            feedback, timeProvider.GetUtcNow());
    }

    private sealed record GradingReply(List<OpenGrade>? Grades);

    // Score is a double because models sometimes reply 85.5; it's rounded when used.
    private sealed record OpenGrade(int Number, double Score, string? Feedback, string? Missing);
}
