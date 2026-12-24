using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Exercises;

/// <summary>
/// Kết quả luyện một từ theo từng dạng bài. Chỉ được ghi qua IExerciseRepository.AddProgressAsync
/// (cộng dồn nguyên tử ở database) vì nhiều phiên có thể cập nhật cùng một từ đồng thời.
/// </summary>
public class WordProgress : BaseEntity<Guid>
{
    public Guid UserId { get; private set; }
    public Guid WordId { get; private set; }
    public string ExerciseType { get; private set; } = string.Empty;
    public int CorrectCount { get; private set; }
    public int WrongCount { get; private set; }
    public DateTime LastPracticedAt { get; private set; }

    private WordProgress() { }
}
