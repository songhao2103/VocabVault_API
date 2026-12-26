using System.Text.Json.Serialization;

namespace VocabVault.Application.Features.Vocabulary.Dtos;

// Request body cho các endpoint có id trên route. Controller ghép id route + body thành command,
// nên client không thể ghi đè id/ownership qua body.

public sealed record UpdateWordRequest(string Text, string? Note, int? Popularity = null);

public sealed record SetWordLearnedRequest([property: JsonRequired] bool IsLearned);

public sealed record WordSenseRequest(
    string PartOfSpeech,
    string VietnameseMeaning,
    string? EnglishDefinition,
    int? SenseOrder,
    string? Note);

public sealed record WordExampleRequest(string EnglishText, string? VietnameseText, string? Note);

public sealed record WordFormRequest(string FormType, string FormText, string? Note);

public sealed record WordPronunciationRequest(string Accent, string Ipa, string? AudioUrl, string? AudioSource);

public sealed record AddWordRelationRequest(Guid TargetWordId, string RelationType, string? Note);

public sealed record AssignWordTopicsRequest(IReadOnlyCollection<Guid> TopicIds);

public sealed record UpdateTopicRequest(string Name, string? Description);

// Dữ liệu con lồng nhau khi tạo Word.

public sealed record CreateWordSenseInput(
    string PartOfSpeech,
    string VietnameseMeaning,
    string? EnglishDefinition,
    int? SenseOrder,
    string? Note,
    IReadOnlyCollection<WordExampleRequest>? Examples);

public sealed record CreateWordFormInput(
    string FormType,
    string FormText,
    string? Note,
    IReadOnlyCollection<WordPronunciationRequest>? Pronunciations);
