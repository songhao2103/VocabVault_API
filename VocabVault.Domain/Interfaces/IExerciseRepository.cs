using System.Linq.Expressions;
using VocabVault.Application.Common.Pagination;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Domain.Interfaces;

public interface IExerciseRepository : IRepository<ExerciseSession>
{
    /// <summary>Các từ của userId thỏa điều kiện dạng bài, kèm kết quả luyện trước đó ở chính dạng bài này.</summary>
    Task<IReadOnlyList<WordCandidate>> GetCandidatesAsync(
        Guid userId, Guid? topicId, string exerciseType, Expression<Func<Word, bool>> eligibility,
        CancellationToken cancellationToken = default);

    Task<int> CountEligibleAsync(
        Guid userId, Guid? topicId, Expression<Func<Word, bool>> eligibility, CancellationToken cancellationToken = default);

    /// <summary>Bản read-only kèm Senses/Examples và Forms/Pronunciations.</summary>
    Task<IReadOnlyList<Word>> GetWordsAsync(
        Guid userId, IReadOnlyCollection<Guid> wordIds, CancellationToken cancellationToken = default);

    /// <summary>Toàn bộ cặp từ - nghĩa trong sổ, dùng để tạo đáp án nhiễu và tìm từ đồng nghĩa.</summary>
    Task<IReadOnlyList<GlossaryEntry>> GetGlossaryAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<PagedList<ExerciseSession>> GetPagedAsync(ExerciseSessionFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Bản read-only kèm câu hỏi.</summary>
    Task<ExerciseSession?> GetOwnedDetailAsync(Guid sessionId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Bản read-only của phiên chứa câu hỏi, kèm mọi câu hỏi.</summary>
    Task<ExerciseSession?> GetOwnedDetailByQuestionIdAsync(Guid questionId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Khóa phiên rồi tải bản tracked kèm câu hỏi. Phải gọi trong transaction; các request khác
    /// cùng sửa phiên này sẽ chờ tới khi transaction kết thúc.
    /// </summary>
    Task<ExerciseSession?> GetOwnedForUpdateAsync(Guid sessionId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Cộng dồn kết quả luyện từ. Số âm dùng để hoàn lại khi câu bị báo lỗi.</summary>
    Task AddProgressAsync(
        Guid userId, string exerciseType, IReadOnlyCollection<WordProgressDelta> deltas, DateTime utcNow,
        CancellationToken cancellationToken = default);
}

public sealed record WordCandidate(Guid WordId, int CorrectCount, int WrongCount, DateTime? LastPracticedAt);

public sealed record GlossaryEntry(Guid WordId, string Text, string PartOfSpeech, string Meaning);

public sealed record WordProgressDelta(Guid WordId, int Correct, int Wrong);

public sealed record ExerciseSessionFilter(Guid UserId, int PageIndex, int PageSize, string? Type, string? Status);
