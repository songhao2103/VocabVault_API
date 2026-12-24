using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Exercises;

/// <summary>
/// Một lần làm bài. Đề và đáp án là bản chụp tại thời điểm sinh,
/// nên sửa hoặc xóa từ sau đó không làm thay đổi lịch sử.
/// </summary>
public class ExerciseSession : AuditableEntity<Guid>
{
    public Guid UserId { get; private set; }
    public string Mode { get; private set; } = ExerciseMode.Single;

    /// <summary>Dạng bài khi Mode = Single; null khi trộn nhiều dạng.</summary>
    public string? Type { get; private set; }
    public Guid? TopicId { get; private set; }
    public string Status { get; private set; } = ExerciseStatus.InProgress;
    public int RequestedCount { get; private set; }
    public int TotalQuestions { get; private set; }

    /// <summary>Số câu đã trả lời, không tính câu bị báo lỗi.</summary>
    public int AnsweredCount { get; private set; }
    public int CorrectCount { get; private set; }
    public int ReportedCount { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    private readonly List<ExerciseQuestion> _questions = [];
    public IReadOnlyCollection<ExerciseQuestion> Questions => _questions.AsReadOnly();

    private ExerciseSession() { }

    /// <param name="type">Dạng bài duy nhất của phiên; null nghĩa là phiên trộn nhiều dạng.</param>
    public static ExerciseSession Create(Guid userId, string? type, Guid? topicId, int requestedCount)
    {
        if (userId == Guid.Empty) throw new ArgumentException("UserId không hợp lệ.", nameof(userId));
        ArgumentOutOfRangeException.ThrowIfLessThan(requestedCount, 1);

        return new ExerciseSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Mode = type is null ? ExerciseMode.Mixed : ExerciseMode.Single,
            Type = type,
            TopicId = topicId,
            RequestedCount = requestedCount
        };
    }

    public ExerciseQuestion AddQuestion(
        string type, string content, string answerKey, string source, IEnumerable<(Guid WordId, Guid? WordSenseId)> words)
    {
        var question = ExerciseQuestion.Create(Id, _questions.Count + 1, type, content, answerKey, source, words);
        _questions.Add(question);
        TotalQuestions = _questions.Count;
        return question;
    }

    public ExerciseQuestion? FindQuestion(Guid questionId) => _questions.FirstOrDefault(x => x.Id == questionId);

    public bool CanAnswer(ExerciseQuestion question) => Status == ExerciseStatus.InProgress && question.IsOpen;

    /// <param name="wordResults">Kết quả riêng từng từ (bài nối cặp); null thì mọi từ nhận kết quả chung của câu.</param>
    public void Answer(
        ExerciseQuestion question,
        string submittedAnswer,
        bool isCorrect,
        decimal score,
        string? feedback,
        IReadOnlyDictionary<Guid, bool>? wordResults,
        DateTime utcNow)
    {
        if (!CanAnswer(question)) throw new InvalidOperationException("Câu hỏi không còn nhận câu trả lời.");
        question.Answer(submittedAnswer, isCorrect, score, feedback, wordResults, utcNow);
        Recalculate(utcNow);
    }

    /// <summary>Báo câu lỗi: câu không còn được tính vào điểm. Cho phép cả khi phiên đã kết thúc.</summary>
    public void Report(ExerciseQuestion question, DateTime utcNow)
    {
        question.Report();
        Recalculate(utcNow);
    }

    public void Abandon()
    {
        if (Status != ExerciseStatus.InProgress) throw new InvalidOperationException("Phiên đã kết thúc.");
        Status = ExerciseStatus.Abandoned;
    }

    private void Recalculate(DateTime utcNow)
    {
        ReportedCount = _questions.Count(x => x.IsReported);
        AnsweredCount = _questions.Count(x => !x.IsReported && x.AnsweredAt is not null);
        CorrectCount = _questions.Count(x => !x.IsReported && x.IsCorrect == true);

        if (Status != ExerciseStatus.InProgress || _questions.Any(x => x.IsOpen)) return;
        Status = ExerciseStatus.Completed;
        CompletedAt = utcNow;
    }
}
