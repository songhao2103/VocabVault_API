namespace VocabVault.Application.Features.AiAssistant.Dtos;

// Các DTO này đồng thời là schema JSON mà AI phải trả về (IAiTextGenerator sinh schema từ kiểu).
// Khi thêm/bớt field, cập nhật prompt tương ứng trong AiAssistantPrompts.

public sealed record WordTranslationDto(
    string Text,
    string SourceLanguage,
    string TargetLanguage,
    IReadOnlyList<WordTranslationPronunciationDto> Pronunciations,
    IReadOnlyList<WordTranslationSenseDto> Senses,
    string? Note);

public sealed record WordTranslationPronunciationDto(string Accent, string Ipa);

public sealed record WordTranslationSenseDto(
    string PartOfSpeech,
    string Meaning,
    string? Definition,
    IReadOnlyList<TranslationExampleDto> Examples);

public sealed record TranslationExampleDto(string Source, string Translation);

public sealed record WordCheckDto(
    bool IsValid,
    string? CorrectedText,
    IReadOnlyList<string> Suggestions,
    IReadOnlyList<string> PartsOfSpeech,
    string Explanation);

public sealed record SentenceCheckDto(
    bool IsCorrect,
    string CorrectedSentence,
    IReadOnlyList<SentenceIssueDto> Issues,
    bool? TargetWordUsedCorrectly,
    string? TargetWordFeedback,
    string Translation,
    string Feedback);

public sealed record SentenceIssueDto(string Type, string Original, string Suggestion, string Explanation);

// ---- Hỗ trợ soạn từ vựng: kiểm tra từng ô nhập liệu ----
// Quy ước: trường Suggested*/Corrected* là null khi nội dung đã đúng, có giá trị khi cần sửa (FE hiện nút "Áp dụng").

public sealed record SenseCheckDto(
    bool IsCorrect,
    bool PartOfSpeechCorrect,
    string? SuggestedPartOfSpeech,
    bool MeaningCorrect,
    string? SuggestedMeaning,
    bool? DefinitionCorrect,
    string? SuggestedDefinition,
    string Explanation);

public sealed record TranslationCheckDto(
    bool IsCorrect,
    string Accuracy,
    string? SuggestedTranslation,
    IReadOnlyList<TranslationIssueDto> Issues,
    bool? TargetWordTranslatedCorrectly,
    string Explanation);

public sealed record TranslationIssueDto(string Type, string Original, string Suggestion, string Explanation);

public sealed record WordFormCheckDto(bool IsCorrect, bool IsApplicable, string? CorrectedText, string Explanation);

public sealed record WordFormSuggestionsDto(IReadOnlyList<SuggestedWordFormDto> Forms);

public sealed record SuggestedWordFormDto(
    string FormType,
    string FormText,
    IReadOnlyList<WordTranslationPronunciationDto> Pronunciations);

public sealed record AiAnswerDto(string Answer, string? SuggestedValue, bool IsOffTopic);

/// <summary>Bản dịch một câu/đoạn văn (không lưu được vào sổ từ).</summary>
public sealed record TextTranslationDto(
    string Text,
    string Translation,
    string SourceLanguage,
    string TargetLanguage,
    string? Note);

// ---- Tra nhanh (app desktop: bôi đen text + phím tắt) ----
// QuickLookupDto không phải schema AI: server tự dựng từ sổ từ hoặc từ kết quả AI.

/// <param name="Kind">"Word": từ/cụm từ ngắn, lưu được vào sổ. "Text": câu/đoạn dài, chỉ dịch.</param>
/// <param name="Source">"Vault": lấy từ sổ từ của người dùng. "Ai": AI vừa dịch.</param>
/// <param name="WordId">Id từ trong sổ khi Source = "Vault", ngược lại null.</param>
/// <param name="CanSave">true khi Kind = "Word" và từ chưa có trong sổ.</param>
/// <param name="Word">Kết quả khi Kind = "Word".</param>
/// <param name="Translation">Kết quả khi Kind = "Text".</param>
public sealed record QuickLookupDto(
    string Kind,
    string Source,
    Guid? WordId,
    bool CanSave,
    WordTranslationDto? Word,
    TextTranslationDto? Translation);
