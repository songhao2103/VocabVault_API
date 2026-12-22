using MediatR;
using VocabVault.Application.Features.AiAssistant.Dtos;
using VocabVault.Application.Features.AiAssistant.Queries;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.AiAssistant.Handlers;

/// <summary>Gọi AI dịch và chuẩn hóa kết quả; dùng chung cho translate-word, translate-text và quick-lookup.</summary>
internal static class AiTranslations
{
    public static async Task<Result<WordTranslationDto>> TranslateWordAsync(
        IAiTextGenerator ai,
        string text,
        string? sourceLanguage,
        string? targetLanguage,
        string? context,
        string? domain,
        CancellationToken cancellationToken)
    {
        var source = AiLanguages.ResolveSource(sourceLanguage);
        var target = AiLanguages.ResolveTarget(targetLanguage);
        var input = text.Trim();

        var result = await ai.GenerateJsonAsync<WordTranslationDto>(
            new AiPrompt(
                AiAssistantPrompts.TranslateWordSystem(),
                AiAssistantPrompts.TranslateWordUser(input, source, target, AiCatalog.TrimToNull(context), AiCatalog.TrimToNull(domain))),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;
        return value with
        {
            Text = string.IsNullOrWhiteSpace(value.Text) ? input : value.Text.Trim(),
            SourceLanguage = source,
            TargetLanguage = target,
            Pronunciations = (value.Pronunciations ?? [])
                .Where(x => !string.IsNullOrWhiteSpace(x?.Ipa))
                .Select(x => x with { Accent = AccentType.Normalize(x.Accent) ?? x.Accent, Ipa = x.Ipa.Trim() })
                .ToArray(),
            Senses = (value.Senses ?? [])
                .Where(x => x is not null && !string.IsNullOrWhiteSpace(x.Meaning))
                .Select(x => x with
                {
                    // Chuẩn hóa về danh mục của sổ từ vựng để FE có thể lưu trực tiếp; giữ nguyên nếu AI trả giá trị lạ.
                    PartOfSpeech = PartOfSpeech.Normalize(x.PartOfSpeech) ?? x.PartOfSpeech,
                    Examples = (x.Examples ?? []).Where(e => e is not null && !string.IsNullOrWhiteSpace(e.Source)).ToArray()
                })
                .ToArray()
        };
    }

    public static async Task<Result<TextTranslationDto>> TranslateTextAsync(
        IAiTextGenerator ai,
        string text,
        string? sourceLanguage,
        string? targetLanguage,
        string? domain,
        CancellationToken cancellationToken)
    {
        var source = AiLanguages.ResolveSource(sourceLanguage);
        var target = AiLanguages.ResolveTarget(targetLanguage);
        var input = text.Trim();

        var result = await ai.GenerateJsonAsync<TextTranslationDto>(
            new AiPrompt(
                AiAssistantPrompts.TranslateTextSystem(),
                AiAssistantPrompts.TranslateTextUser(input, source, target, AiCatalog.TrimToNull(domain))),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;
        return value with
        {
            Text = input,
            Translation = value.Translation?.Trim() ?? string.Empty,
            SourceLanguage = source,
            TargetLanguage = target,
            Note = AiCatalog.TrimToNull(value.Note)
        };
    }
}

internal sealed class TranslateTextHandler(IAiTextGenerator ai)
    : IRequestHandler<TranslateTextQuery, Result<TextTranslationDto>>
{
    public Task<Result<TextTranslationDto>> Handle(TranslateTextQuery request, CancellationToken cancellationToken)
        => AiTranslations.TranslateTextAsync(
            ai, request.Text, request.SourceLanguage, request.TargetLanguage, request.Domain, cancellationToken);
}

internal static class QuickLookupKind
{
    public const string Word = "Word";
    public const string Text = "Text";
}

internal static class QuickLookupSource
{
    public const string Vault = "Vault";
    public const string Ai = "Ai";
}

internal sealed class QuickLookupHandler(IAiTextGenerator ai, IWordRepository words, ICurrentUserService currentUser)
    : IRequestHandler<QuickLookupQuery, Result<QuickLookupDto>>
{
    /// <summary>Lĩnh vực mặc định khi client không gửi Domain.</summary>
    public const string DefaultDomain = "Information Technology (software development)";

    private static readonly Error Unauthenticated =
        new("Auth.Unauthenticated", "Không xác định được người dùng hiện tại.", ErrorType.Unauthorized);

    public async Task<Result<QuickLookupDto>> Handle(QuickLookupQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return Unauthenticated;

        var domain = AiCatalog.TrimToNull(request.Domain) ?? DefaultDomain;
        var text = VocabularyText.Normalize(request.Text);
        var word = TryGetWord(text);

        if (word is null)
        {
            var translation = await AiTranslations.TranslateTextAsync(
                ai, text, AiLanguages.English, AiLanguages.Vietnamese, domain, cancellationToken);
            if (translation.IsFailure) return translation.Error!;
            return new QuickLookupDto(QuickLookupKind.Text, QuickLookupSource.Ai, null, false, null, translation.Value);
        }

        // 1. Tra sổ từ trước để không tốn lượt gọi AI.
        var saved = await FindInVaultAsync(userId, word, cancellationToken);
        if (saved is not null) return FromVault(saved);

        // 2. Chưa có thì hỏi AI.
        var result = await AiTranslations.TranslateWordAsync(
            ai, word, AiLanguages.English, AiLanguages.Vietnamese, context: null, domain, cancellationToken);
        if (result.IsFailure) return result.Error!;

        // AI trả từ ở dạng gốc ("running" → "run"): nếu dạng gốc đã có trong sổ thì hiện bản trong sổ.
        var aiText = result.Value.Text;
        if (!string.Equals(aiText, word, StringComparison.OrdinalIgnoreCase) && aiText.Length <= AiAssistantLimits.MaxWordLength)
        {
            saved = await FindInVaultAsync(userId, aiText, cancellationToken);
            if (saved is not null) return FromVault(saved);
        }

        return new QuickLookupDto(QuickLookupKind.Word, QuickLookupSource.Ai, null, CanSave: true, result.Value, null);
    }

    /// <summary>Text ngắn (≤ QuickLookupMaxWords từ) là từ/cụm từ; bỏ dấu câu và ngoặc ở hai đầu. Trả null nếu là câu.</summary>
    private static string? TryGetWord(string text)
    {
        var trimmed = text.Trim(TrimChars);
        if (trimmed.Length == 0 || trimmed.Length > AiAssistantLimits.MaxWordLength) return null;
        if (trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > AiAssistantLimits.QuickLookupMaxWords) return null;
        return trimmed;
    }

    private static readonly char[] TrimChars =
        ['.', ',', ';', ':', '!', '?', '"', '\'', '`', '(', ')', '[', ']', '{', '}', '<', '>', '“', '”', '‘', '’', '«', '»', '*', '-', '–', '—', ' '];

    private Task<Word?> FindInVaultAsync(Guid userId, string text, CancellationToken cancellationToken)
    {
        var normalized = VocabularyText.Normalize(text);
        return words.FindOwnedDetailByTextAsync(
            userId, VocabularyText.ToSlug(normalized), normalized.ToLowerInvariant(), cancellationToken);
    }

    private static QuickLookupDto FromVault(Word word)
    {
        var baseForm = word.Forms.FirstOrDefault(x => x.FormType == WordFormType.Base);
        var dto = new WordTranslationDto(
            word.Text,
            AiLanguages.English,
            AiLanguages.Vietnamese,
            (baseForm?.Pronunciations ?? [])
                .OrderBy(x => x.Accent)
                .Select(x => new WordTranslationPronunciationDto(x.Accent, x.Ipa))
                .ToArray(),
            word.Senses
                .OrderBy(x => x.SenseOrder).ThenBy(x => x.CreatedAt)
                .Select(x => new WordTranslationSenseDto(
                    x.PartOfSpeech,
                    x.VietnameseMeaning,
                    x.EnglishDefinition,
                    x.Examples
                        .OrderBy(e => e.CreatedAt)
                        .Select(e => new TranslationExampleDto(e.EnglishText, e.VietnameseText ?? string.Empty))
                        .ToArray()))
                .ToArray(),
            word.Note);

        return new QuickLookupDto(QuickLookupKind.Word, QuickLookupSource.Vault, word.Id, CanSave: false, dto, null);
    }
}
