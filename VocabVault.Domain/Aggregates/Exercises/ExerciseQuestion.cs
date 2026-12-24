using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Exercises;

/// <summary>Một câu hỏi kèm câu trả lời của người học. Các trường JSON có cấu trúc riêng theo từng dạng bài.</summary>
public class ExerciseQuestion : BaseEntity<Guid>
{
    public Guid SessionId { get; private set; }
    public int QuestionOrder { get; private set; }
    public string Type { get; private set; } = string.Empty;

    /// <summary>JSON phần người học được thấy.</summary>
    public string Content { get; private set; } = string.Empty;

    /// <summary>JSON đáp án; chỉ được trả ra API sau khi câu đã đóng.</summary>
    public string AnswerKey { get; private set; } = string.Empty;
    public string Source { get; private set; } = ExerciseSource.Vault;

    /// <summary>JSON câu trả lời đã nộp.</summary>
    public string? SubmittedAnswer { get; private set; }
    public bool? IsCorrect { get; private set; }

    /// <summary>Điểm từ 0 đến 1.</summary>
    public decimal? Score { get; private set; }

    /// <summary>JSON nhận xét của AI.</summary>
    public string? Feedback { get; private set; }
    public DateTime? AnsweredAt { get; private set; }
    public bool IsReported { get; private set; }

    public ExerciseSession Session { get; private set; } = null!;

    private readonly List<ExerciseQuestionWord> _words = [];
    public IReadOnlyCollection<ExerciseQuestionWord> Words => _words.AsReadOnly();

    /// <summary>Chưa trả lời và chưa bị báo lỗi.</summary>
    public bool IsOpen => AnsweredAt is null && !IsReported;

    private ExerciseQuestion() { }

    internal static ExerciseQuestion Create(
        Guid sessionId, int order, string type, string content, string answerKey, string source,
        IEnumerable<(Guid WordId, Guid? WordSenseId)> words)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(answerKey);

        var question = new ExerciseQuestion
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            QuestionOrder = order,
            Type = ExerciseTypes.Normalize(type) ?? throw new ArgumentException($"Dạng bài '{type}' không hợp lệ.", nameof(type)),
            Content = content,
            AnswerKey = answerKey,
            Source = source
        };
        question._words.AddRange(words.Select(x => ExerciseQuestionWord.Create(question.Id, x.WordId, x.WordSenseId)));
        return question;
    }

    internal void Answer(
        string submittedAnswer, bool isCorrect, decimal score, string? feedback,
        IReadOnlyDictionary<Guid, bool>? wordResults, DateTime utcNow)
    {
        SubmittedAnswer = submittedAnswer;
        IsCorrect = isCorrect;
        Score = Math.Clamp(score, 0m, 1m);
        Feedback = feedback;
        AnsweredAt = utcNow;

        foreach (var word in _words)
            word.SetResult(wordResults is not null && wordResults.TryGetValue(word.WordId, out var result) ? result : isCorrect);
    }

    internal void Report() => IsReported = true;
}

/// <summary>Từ (và nghĩa) được hỏi trong một câu; bài nối cặp có nhiều từ trong một câu.</summary>
public class ExerciseQuestionWord
{
    public Guid QuestionId { get; private set; }
    public Guid WordId { get; private set; }

    /// <summary>Null khi câu không hỏi nghĩa cụ thể hoặc nghĩa đã bị xóa khỏi sổ từ.</summary>
    public Guid? WordSenseId { get; private set; }
    public bool? IsCorrect { get; private set; }

    private ExerciseQuestionWord() { }

    internal static ExerciseQuestionWord Create(Guid questionId, Guid wordId, Guid? wordSenseId)
        => new() { QuestionId = questionId, WordId = wordId, WordSenseId = wordSenseId };

    internal void SetResult(bool isCorrect) => IsCorrect = isCorrect;
}
