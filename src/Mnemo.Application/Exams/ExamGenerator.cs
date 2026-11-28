using Mnemo.Application.Llm;
using Mnemo.Application.Retrieval;
using Mnemo.Domain.Exams;

namespace Mnemo.Application.Exams;

/// <summary>
/// Writes an exam for one subject (optionally one note) in a single LLM call.
/// The app decides which chunk and which type each question gets; the model only writes them.
/// </summary>
public sealed class ExamGenerator(
    IChunkCatalog catalog,
    ExamChunkSampler sampler,
    StructuredLlmCaller llm,
    LlmOptions options,
    Random random)
{
    /// <summary>About 60% multiple choice and 40% open questions.</summary>
    public const double MultipleChoiceShare = 0.6;

    /// <exception cref="ArgumentOutOfRangeException">The question count is outside 1–10.</exception>
    /// <exception cref="NoNotesForExamException">The subject or note has no chunks.</exception>
    /// <exception cref="LlmException">The model failed or kept returning invalid exams.</exception>
    public async Task<Exam> GenerateAsync(ExamRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(request.QuestionCount, ExamRequest.MinQuestionCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(request.QuestionCount, ExamRequest.MaxQuestionCount);

        var chunks = await catalog.GetChunksAsync(request.SubjectId, request.NoteId, cancellationToken);
        if (chunks.Count == 0)
        {
            throw new NoNotesForExamException(request.SubjectId, request.NoteId);
        }

        var picked = sampler.Pick(chunks, request.QuestionCount);
        var types = AssignTypes(picked.Count);
        var slots = picked.Zip(types, (chunk, type) => (chunk, type)).ToList();

        var llmRequest = new LlmRequest(options.ExamModel, ExamPromptBuilder.GenerationSystemPrompt,
            ExamPromptBuilder.BuildGenerationPrompt(slots), Temperature: 0.7);
        var reply = await llm.CompleteJsonAsync<GeneratedExam>(llmRequest, exam => Validate(exam, types), cancellationToken);

        var questions = reply.Questions!
            .OrderBy(question => question.Number)
            .Select((question, index) => ToExamQuestion(question, slots[index].chunk, slots[index].type))
            .ToList();
        return new Exam(request.SubjectId, questions);
    }

    private List<QuestionType> AssignTypes(int count)
    {
        var multipleChoiceCount = (int)Math.Round(count * MultipleChoiceShare, MidpointRounding.AwayFromZero);
        var types = Enumerable.Repeat(QuestionType.MultipleChoice, multipleChoiceCount)
            .Concat(Enumerable.Repeat(QuestionType.Open, count - multipleChoiceCount))
            .ToArray();
        random.Shuffle(types);
        return [.. types];
    }

    private static IReadOnlyList<string> Validate(GeneratedExam exam, IReadOnlyList<QuestionType> types)
    {
        if (exam.Questions is null || exam.Questions.Count != types.Count)
        {
            return [$"\"questions\" must contain exactly {types.Count} questions."];
        }

        var problems = new List<string>();
        var numbers = exam.Questions.Select(question => question.Number).Order().ToList();
        if (!numbers.SequenceEqual(Enumerable.Range(1, types.Count)))
        {
            problems.Add($"Question numbers must be 1 to {types.Count}, each once.");
            return problems;
        }

        foreach (var question in exam.Questions)
        {
            problems.AddRange(ValidateQuestion(question, types[question.Number - 1]));
        }

        return problems;
    }

    private static IEnumerable<string> ValidateQuestion(GeneratedQuestion question, QuestionType expectedType)
    {
        var label = $"Question {question.Number}";
        if (question.Type != ExamPromptBuilder.ToJsonType(expectedType))
        {
            yield return $"{label} must be of type \"{ExamPromptBuilder.ToJsonType(expectedType)}\".";
        }

        if (string.IsNullOrWhiteSpace(question.Question))
        {
            yield return $"{label} has no question text.";
        }

        if (expectedType == QuestionType.Open)
        {
            if (string.IsNullOrWhiteSpace(question.ExpectedAnswer))
            {
                yield return $"{label} needs \"expected_answer\".";
            }

            yield break;
        }

        var options = question.Options ?? [];
        if (options.Count != ExamPromptBuilder.OptionCount
            || options.Any(string.IsNullOrWhiteSpace)
            || options.Select(option => option.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count)
        {
            yield return $"{label} needs exactly {ExamPromptBuilder.OptionCount} different, non-empty options.";
        }

        if (question.CorrectOption is not (>= 0 and < ExamPromptBuilder.OptionCount))
        {
            yield return $"{label} needs \"correct_option\" between 0 and {ExamPromptBuilder.OptionCount - 1}.";
        }

        if (string.IsNullOrWhiteSpace(question.Explanation))
        {
            yield return $"{label} needs \"explanation\".";
        }
    }

    private ExamQuestion ToExamQuestion(GeneratedQuestion question, RetrievedChunk source, QuestionType type)
    {
        if (type == QuestionType.Open)
        {
            return new ExamQuestion(question.Number, type, question.Question!.Trim(), [], null,
                question.ExpectedAnswer!.Trim(), source);
        }

        // Models tend to put the correct option first; shuffle so its position gives nothing away.
        var correct = question.Options![question.CorrectOption!.Value].Trim();
        var options = question.Options.Select(option => option.Trim()).ToArray();
        random.Shuffle(options);
        return new ExamQuestion(question.Number, type, question.Question!.Trim(), options,
            Array.IndexOf(options, correct), question.Explanation!.Trim(), source);
    }

    private sealed record GeneratedExam(List<GeneratedQuestion>? Questions);

    private sealed record GeneratedQuestion(
        int Number,
        string? Type,
        string? Question,
        List<string>? Options,
        int? CorrectOption,
        string? Explanation,
        string? ExpectedAnswer);
}
