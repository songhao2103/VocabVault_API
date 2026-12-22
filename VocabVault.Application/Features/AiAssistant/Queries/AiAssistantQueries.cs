using MediatR;
using VocabVault.Application.Features.AiAssistant.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.AiAssistant.Queries;

// Các use case AI chỉ đọc/sinh dữ liệu, không ghi DB nên đặt là query.

/// <param name="SourceLanguage">"en" hoặc "vi"; mặc định "en".</param>
/// <param name="TargetLanguage">"en" hoặc "vi"; mặc định "vi".</param>
/// <param name="Context">Câu ngữ cảnh chứa từ (tùy chọn) để AI chọn nghĩa phù hợp.</param>
public sealed record TranslateWordQuery(
    string Text,
    string? SourceLanguage,
    string? TargetLanguage,
    string? Context) : IRequest<Result<WordTranslationDto>>;

/// <summary>Dịch một câu/đoạn văn.</summary>
/// <param name="Domain">Lĩnh vực để AI chọn thuật ngữ (tùy chọn), ví dụ "Information Technology".</param>
public sealed record TranslateTextQuery(
    string Text,
    string? SourceLanguage,
    string? TargetLanguage,
    string? Domain) : IRequest<Result<TextTranslationDto>>;

/// <summary>
/// Tra nhanh text người dùng bôi đen: text ngắn được tra trong sổ từ trước, không có mới gọi AI;
/// câu dài thì dịch bằng AI. Luôn là chiều en → vi.
/// </summary>
/// <param name="Domain">Lĩnh vực ưu tiên khi chọn nghĩa; null thì dùng mặc định Công nghệ thông tin.</param>
public sealed record QuickLookupQuery(string Text, string? Domain) : IRequest<Result<QuickLookupDto>>;

public sealed record CheckWordQuery(string Text) : IRequest<Result<WordCheckDto>>;

/// <param name="TargetWord">Từ vựng người dùng đang luyện (tùy chọn); AI kiểm tra từ này có được dùng đúng không.</param>
public sealed record CheckSentenceQuery(string Sentence, string? TargetWord) : IRequest<Result<SentenceCheckDto>>;

/// <param name="PartOfSpeech">Một giá trị trong danh mục PartOfSpeech.</param>
/// <param name="EnglishDefinition">Tùy chọn; null thì kết quả DefinitionCorrect cũng là null.</param>
public sealed record CheckSenseQuery(
    string Word,
    string PartOfSpeech,
    string VietnameseMeaning,
    string? EnglishDefinition) : IRequest<Result<SenseCheckDto>>;

/// <param name="SourceLanguage">"en" hoặc "vi"; mặc định "en".</param>
/// <param name="TargetLanguage">"en" hoặc "vi"; mặc định "vi"; phải khác SourceLanguage.</param>
/// <param name="TargetWord">Từ đang học (tùy chọn); AI kiểm tra thêm từ này có được dịch đúng nghĩa không.</param>
/// <param name="TargetMeaning">Nghĩa đang gắn với câu (tùy chọn), giúp AI hiểu từ được dùng theo nghĩa nào.</param>
public sealed record CheckTranslationQuery(
    string Source,
    string Translation,
    string? SourceLanguage,
    string? TargetLanguage,
    string? TargetWord,
    string? TargetMeaning) : IRequest<Result<TranslationCheckDto>>;

/// <param name="FormType">Một giá trị trong danh mục WordFormType.</param>
public sealed record CheckWordFormQuery(string BaseWord, string FormType, string FormText)
    : IRequest<Result<WordFormCheckDto>>;

/// <param name="PartsOfSpeech">Tùy chọn; chỉ gợi ý dạng của các từ loại này.</param>
public sealed record SuggestWordFormsQuery(string Text, IReadOnlyList<string>? PartsOfSpeech)
    : IRequest<Result<WordFormSuggestionsDto>>;

/// <param name="Field">Ô nhập liệu đang hỏi, một giá trị trong AiAskField.</param>
/// <param name="Value">Giá trị hiện tại của ô (tùy chọn).</param>
/// <param name="Word">Từ đang soạn (tùy chọn).</param>
public sealed record AskAiQuery(
    string Question,
    string Field,
    string? Value,
    string? Word,
    AskAiContext? Context) : IRequest<Result<AiAnswerDto>>;

public sealed record AskAiContext(
    string? PartOfSpeech,
    string? VietnameseMeaning,
    string? EnglishDefinition,
    string? ExampleEnglish);
