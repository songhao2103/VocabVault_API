using System.Linq.Expressions;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Exercises.Types;

/// <summary>
/// Một dạng bài tập: biết từ nào dùng được, cách sinh đề và cách chấm.
/// Thêm dạng mới: thêm hằng số ở ExerciseTypes, viết class này và đăng ký trong AddExerciseTypes.
/// </summary>
internal interface IExerciseType
{
    string Type { get; }

    /// <summary>Có thể gọi AI khi sinh đề hoặc chấm, nên cần quyền AiAssistant.Use.</summary>
    bool RequiresAi => false;

    /// <summary>Số từ lấy cho mỗi câu hỏi.</summary>
    int WordsPerQuestion => 1;

    /// <summary>Số từ tối thiểu trong sổ để sinh được một câu.</summary>
    int MinWords => 1;

    /// <summary>Điều kiện dữ liệu của từ, được dịch sang SQL.</summary>
    Expression<Func<Word, bool>> CanUse { get; }

    /// <summary>
    /// Sinh đề cho cả danh sách từ. Từ không sinh được câu thì bỏ qua;
    /// Error chỉ có khi dịch vụ bên ngoài lỗi (các câu đã sinh được vẫn nằm trong Drafts).
    /// </summary>
    Task<GenerationResult> GenerateAsync(
        IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken);

    /// <summary>Chấm câu trả lời. Trả lỗi nếu câu trả lời sai định dạng hoặc không chấm được.</summary>
    Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken);
}

internal sealed record ExerciseContext(IReadOnlyList<GlossaryEntry> Glossary);

internal sealed record QuestionDraft(
    object Content, AnswerKeyDto AnswerKey, string Source, IReadOnlyList<(Guid WordId, Guid? WordSenseId)> Words);

internal sealed record GenerationResult(IReadOnlyList<QuestionDraft> Drafts, Error? Error = null)
{
    public static Task<GenerationResult> Of(IEnumerable<QuestionDraft?> drafts)
        => Task.FromResult(new GenerationResult(drafts.OfType<QuestionDraft>().ToArray()));
}

/// <param name="Content">JSON nội dung đề.</param>
internal sealed record GradingInput(string Content, AnswerKeyDto AnswerKey, SubmittedAnswerDto Submitted);

/// <param name="WordResults">Kết quả riêng từng từ khi câu có nhiều từ; null thì dùng IsCorrect cho mọi từ.</param>
internal sealed record GradeResult(
    bool IsCorrect, decimal Score, ExerciseFeedbackDto? Feedback = null, IReadOnlyDictionary<Guid, bool>? WordResults = null)
{
    public static GradeResult Of(bool isCorrect) => new(isCorrect, isCorrect ? 1m : 0m);
}
