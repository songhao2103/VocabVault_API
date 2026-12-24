using System.Text.Json;
using VocabVault.Application.Features.Vocabulary.Dtos;

namespace VocabVault.Application.Features.Exercises.Dtos;

/// <param name="RequiresAi">Dạng bài cần quyền AiAssistant.Use.</param>
/// <param name="IsAllowed">Người dùng hiện tại có quyền làm dạng bài này.</param>
/// <param name="AvailableWords">Số từ trong sổ đủ dữ liệu cho dạng bài.</param>
/// <param name="MinWords">Số từ tối thiểu để sinh được một câu.</param>
public sealed record ExerciseTypeDto(string Type, bool RequiresAi, bool IsAllowed, int AvailableWords, int MinWords);

public sealed record ExerciseSessionSummaryDto(
    Guid Id,
    string Mode,
    string? Type,
    Guid? TopicId,
    string Status,
    int RequestedCount,
    int TotalQuestions,
    int AnsweredCount,
    int CorrectCount,
    int ReportedCount,
    DateTime CreatedAt,
    DateTime? CompletedAt);

public sealed record ExerciseSessionDto(ExerciseSessionSummaryDto Session, IReadOnlyList<ExerciseQuestionDto> Questions);

/// <param name="Content">Nội dung đề, cấu trúc phụ thuộc Type.</param>
/// <param name="Result">Null khi câu chưa trả lời; đáp án chỉ có trong Result.</param>
public sealed record ExerciseQuestionDto(
    Guid Id, int Order, string Type, string Source, JsonElement Content, ExerciseResultDto? Result);

/// <param name="IsCorrect">Null khi câu bị báo lỗi trước lúc trả lời.</param>
/// <param name="Submitted">Câu trả lời đã nộp; null khi câu bị báo lỗi trước lúc trả lời.</param>
public sealed record ExerciseResultDto(
    bool? IsCorrect,
    decimal? Score,
    bool IsReported,
    SubmittedAnswerDto? Submitted,
    AnswerKeyDto AnswerKey,
    ExerciseFeedbackDto? Feedback,
    IReadOnlyList<Guid> WordIds,
    DateTime? AnsweredAt);

public sealed record AnswerResultDto(ExerciseQuestionDto Question, ExerciseSessionSummaryDto Session);

public sealed record SubmittedAnswerDto(string? Answer, IReadOnlyList<PairDto>? Pairs, bool Skipped);

public sealed record PairDto(string LeftId, string RightId);

/// <summary>Đáp án; mỗi dạng bài chỉ dùng một vài trường, trường không dùng là null.</summary>
public sealed record AnswerKeyDto
{
    /// <summary>Các đáp án gõ tay được chấp nhận; phần tử đầu là đáp án chính.</summary>
    public IReadOnlyList<string>? AcceptedAnswers { get; init; }
    public string? CorrectOptionId { get; init; }
    public IReadOnlyList<PairDto>? Pairs { get; init; }

    /// <summary>Câu mẫu để tham khảo (dịch câu); không phải đáp án duy nhất.</summary>
    public string? SampleAnswer { get; init; }
    public string? Translation { get; init; }
    public AudioAttributionDto? AudioAttribution { get; init; }
}

public sealed record ExerciseFeedbackDto(
    bool GrammarCorrect,
    bool MeaningCorrect,
    bool WordUsedCorrectly,
    string CorrectedAnswer,
    IReadOnlyList<ExerciseIssueDto> Issues,
    string Comment);

public sealed record ExerciseIssueDto(string Original, string Suggestion, string Explanation);

// ---- Content của từng dạng bài ----

public sealed record OptionDto(string Id, string Text);

public sealed record FlashcardContent(
    string Word, string PartOfSpeech, string? Ipa,
    string Meaning, string? EnglishDefinition, string? ExampleEnglish, string? ExampleVietnamese);

public sealed record MeaningChoiceContent(string Word, string PartOfSpeech, IReadOnlyList<OptionDto> Options);

public sealed record MatchPairsContent(IReadOnlyList<OptionDto> Left, IReadOnlyList<OptionDto> Right);

public sealed record TypeWordContent(string Meaning, string PartOfSpeech);

public sealed record DictationContent(string AudioUrl, string Accent);

public sealed record WordFormContent(string Word, string FormType);

public sealed record FillBlankContent(string Sentence, string Meaning, string PartOfSpeech);

public sealed record TranslateSentenceContent(string VietnameseText, string RequiredWord, string PartOfSpeech, string Meaning);

public sealed record MakeSentenceContent(string Word, string PartOfSpeech, string Meaning);

/// <summary>Body của API nộp bài.</summary>
public sealed record AnswerQuestionRequest(string? Answer, IReadOnlyList<PairDto>? Pairs, bool Skip = false);
