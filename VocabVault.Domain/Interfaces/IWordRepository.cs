using VocabVault.Application.Common.Pagination;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Domain.Interfaces;

public interface IWordRepository : IRepository<Word>
{
    /// <summary>
    /// Lấy Word (tracked) kèm toàn bộ aggregate: Senses/Examples, Forms/Pronunciations, WordTopics.
    /// Trả về null nếu Word không tồn tại, đã xóa mềm hoặc không thuộc userId.
    /// </summary>
    Task<Word?> GetOwnedAggregateAsync(Guid wordId, Guid userId, CancellationToken cancellationToken = default);

    Task<Word?> GetOwnedAggregateBySenseIdAsync(Guid senseId, Guid userId, CancellationToken cancellationToken = default);

    Task<Word?> GetOwnedAggregateByExampleIdAsync(Guid exampleId, Guid userId, CancellationToken cancellationToken = default);

    Task<Word?> GetOwnedAggregateByFormIdAsync(Guid formId, Guid userId, CancellationToken cancellationToken = default);

    Task<Word?> GetOwnedAggregateByPronunciationIdAsync(Guid pronunciationId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Bản read-only kèm Senses/Examples, Forms/Pronunciations và WordTopics.Topic.</summary>
    Task<Word?> GetOwnedDetailAsync(Guid wordId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tìm Word (read-only, kèm Senses/Examples và Forms/Pronunciations) của userId khớp chính xác với từ cần tra:
    /// Slug trùng <paramref name="slug"/>, hoặc có một WordForm có FormText trùng <paramref name="lowerText"/> (không phân biệt hoa thường).
    /// Ưu tiên khớp theo Slug.
    /// </summary>
    Task<Word?> FindOwnedDetailByTextAsync(Guid userId, string slug, string lowerText, CancellationToken cancellationToken = default);

    /// <summary>
    /// Từ chưa thuộc xếp trước, rồi độ phổ biến giảm dần (chưa đánh giá xếp cuối nhóm), rồi tới SortBy/Descending.
    /// Nếu có TimeDescending thì chỉ xếp theo thời gian tạo.
    /// </summary>
    Task<PagedList<Word>> GetPagedAsync(WordListFilter filter, CancellationToken cancellationToken = default);

    /// <summary>Đếm từ của userId; New là số từ được tạo từ <paramref name="newSince"/> (UTC) trở đi.</summary>
    Task<WordCounts> GetCountsAsync(Guid userId, DateTime newSince, CancellationToken cancellationToken = default);
}

public sealed record WordListFilter(
    Guid UserId,
    int PageIndex,
    int PageSize,
    string? SearchSlug,
    Guid? TopicId,
    string? PartOfSpeech,
    int? Popularity,
    bool? IsLearned,
    WordSortField SortBy,
    bool Descending,
    bool? TimeDescending = null);

public sealed record WordCounts(int Total, int Unlearned, int New);

public enum WordSortField { CreatedAt, Text }
