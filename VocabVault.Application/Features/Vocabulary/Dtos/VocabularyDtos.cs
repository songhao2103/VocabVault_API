namespace VocabVault.Application.Features.Vocabulary.Dtos;

public sealed record WordSummaryDto(
    Guid Id,
    string Text,
    string Slug,
    string? Note,
    int? Popularity,
    bool IsLearned,
    IReadOnlyCollection<string> PartsOfSpeech,
    IReadOnlyCollection<string> VietnameseMeanings,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record WordDetailDto(
    Guid Id,
    string Text,
    string Slug,
    string? Note,
    int? Popularity,
    bool IsLearned,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyCollection<WordSenseDto> Senses,
    IReadOnlyCollection<WordFormDto> Forms,
    IReadOnlyCollection<TopicDto> Topics,
    IReadOnlyCollection<WordRelationDto> Relations);

public sealed record WordSenseDto(
    Guid Id,
    Guid WordId,
    string PartOfSpeech,
    string VietnameseMeaning,
    string? EnglishDefinition,
    int SenseOrder,
    string? Note,
    IReadOnlyCollection<WordExampleDto> Examples);

public sealed record WordExampleDto(
    Guid Id,
    Guid WordSenseId,
    string EnglishText,
    string? VietnameseText,
    string? Note);

public sealed record WordFormDto(
    Guid Id,
    Guid WordId,
    string FormType,
    string FormText,
    string? Note,
    IReadOnlyCollection<WordPronunciationDto> Pronunciations);

public sealed record WordPronunciationDto(
    Guid Id,
    Guid WordFormId,
    string Accent,
    string Ipa,
    string? AudioUrl,
    string? AudioSource,
    AudioAttributionDto? AudioAttribution = null);

/// <summary>Thông tin ghi nguồn bắt buộc hiển thị với audio do hệ thống tải về; null với link User tự nhập.</summary>
public sealed record AudioAttributionDto(string? Author, string License, string? LicenseUrl, string SourceUrl);

/// <summary>
/// Quan hệ nhìn từ phía Word đang xem. IsOutgoing = true khi Word đang xem là SourceWord
/// (quan trọng với quan hệ có hướng như Derived).
/// </summary>
public sealed record WordRelationDto(
    Guid Id,
    string RelationType,
    Guid RelatedWordId,
    string RelatedWordText,
    bool IsOutgoing,
    string? Note);

public sealed record TopicDto(Guid Id, string Name, string Slug, string? Description, bool IsSystem);
