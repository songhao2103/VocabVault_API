using MediatR;
using VocabVault.Application.Features.AiAssistant.Dtos;
using VocabVault.Application.Features.AiAssistant.Queries;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.AiAssistant.Handlers;

// Handler cho các API hỗ trợ soạn từ vựng (kiểm tra từng ô nhập liệu).
// Không tin hoàn toàn vào AI: enum được chuẩn hóa về danh mục, các trường suy ra được (isCorrect, null theo quy ước)
// được tính lại ở server để FE luôn nhận dữ liệu nhất quán.

internal sealed class CheckSenseHandler(IAiTextGenerator ai)
    : IRequestHandler<CheckSenseQuery, Result<SenseCheckDto>>
{
    public async Task<Result<SenseCheckDto>> Handle(CheckSenseQuery request, CancellationToken cancellationToken)
    {
        var partOfSpeech = PartOfSpeech.Normalize(request.PartOfSpeech)!;
        var meaning = request.VietnameseMeaning.Trim();
        var definition = AiCatalog.TrimToNull(request.EnglishDefinition);

        var result = await ai.GenerateJsonAsync<SenseCheckDto>(
            new AiPrompt(
                AiAssistantPrompts.CheckSenseSystem(),
                AiAssistantPrompts.CheckSenseUser(request.Word.Trim(), partOfSpeech, meaning, definition)),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;

        string? suggestedPartOfSpeech = null;
        if (!string.IsNullOrWhiteSpace(value.SuggestedPartOfSpeech))
        {
            suggestedPartOfSpeech = PartOfSpeech.Normalize(value.SuggestedPartOfSpeech);
            if (suggestedPartOfSpeech is null) return AiErrors.InvalidResponse;
        }
        // AI "gợi ý" đúng từ loại người dùng đã chọn nghĩa là từ loại đó đúng.
        var partOfSpeechCorrect = value.PartOfSpeechCorrect || suggestedPartOfSpeech == partOfSpeech;
        if (partOfSpeechCorrect) suggestedPartOfSpeech = null;

        // suggestedMeaning được phép có cả khi meaningCorrect = true (cách diễn đạt sát hơn), nhưng bỏ nếu trùng giá trị cũ.
        var suggestedMeaning = DifferentOrNull(value.SuggestedMeaning, meaning);
        var meaningCorrect = value.MeaningCorrect;

        bool? definitionCorrect = definition is null ? null : value.DefinitionCorrect ?? true;
        var suggestedDefinition = definitionCorrect == false ? DifferentOrNull(value.SuggestedDefinition, definition) : null;

        return new SenseCheckDto(
            IsCorrect: partOfSpeechCorrect && meaningCorrect && definitionCorrect != false,
            PartOfSpeechCorrect: partOfSpeechCorrect,
            SuggestedPartOfSpeech: suggestedPartOfSpeech,
            MeaningCorrect: meaningCorrect,
            SuggestedMeaning: suggestedMeaning,
            DefinitionCorrect: definitionCorrect,
            SuggestedDefinition: suggestedDefinition,
            Explanation: value.Explanation?.Trim() ?? string.Empty);
    }

    private static string? DifferentOrNull(string? suggestion, string? current)
    {
        var trimmed = AiCatalog.TrimToNull(suggestion);
        return trimmed is null || string.Equals(trimmed, current, StringComparison.OrdinalIgnoreCase) ? null : trimmed;
    }
}

internal sealed class CheckTranslationHandler(IAiTextGenerator ai)
    : IRequestHandler<CheckTranslationQuery, Result<TranslationCheckDto>>
{
    public async Task<Result<TranslationCheckDto>> Handle(CheckTranslationQuery request, CancellationToken cancellationToken)
    {
        var sourceLanguage = AiLanguages.ResolveSource(request.SourceLanguage);
        var targetLanguage = AiLanguages.ResolveTarget(request.TargetLanguage);
        var targetWord = AiCatalog.TrimToNull(request.TargetWord);

        var result = await ai.GenerateJsonAsync<TranslationCheckDto>(
            new AiPrompt(
                AiAssistantPrompts.CheckTranslationSystem(),
                AiAssistantPrompts.CheckTranslationUser(
                    request.Source.Trim(),
                    request.Translation.Trim(),
                    sourceLanguage,
                    targetLanguage,
                    targetWord,
                    AiCatalog.TrimToNull(request.TargetMeaning))),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;
        var accuracy = AiCatalog.Normalize(TranslationAccuracy.All, value.Accuracy);
        if (accuracy is null) return AiErrors.InvalidResponse;

        var isCorrect = accuracy == TranslationAccuracy.Correct;
        var issues = (value.Issues ?? [])
            .Where(x => x is not null)
            .Select(x => x with
            {
                Type = AiCatalog.Normalize(TranslationIssueType.All, x.Type)!,
                Original = x.Original?.Trim() ?? string.Empty,
                Suggestion = x.Suggestion?.Trim() ?? string.Empty,
                Explanation = x.Explanation?.Trim() ?? string.Empty
            })
            // Loại issue có type ngoài danh mục thay vì làm hỏng cả kết quả.
            .Where(x => x.Type is not null)
            .ToArray();

        return new TranslationCheckDto(
            IsCorrect: isCorrect,
            Accuracy: accuracy,
            SuggestedTranslation: isCorrect ? null : AiCatalog.TrimToNull(value.SuggestedTranslation),
            Issues: issues,
            TargetWordTranslatedCorrectly: targetWord is null ? null : value.TargetWordTranslatedCorrectly,
            Explanation: value.Explanation?.Trim() ?? string.Empty);
    }
}

internal sealed class CheckWordFormHandler(IAiTextGenerator ai)
    : IRequestHandler<CheckWordFormQuery, Result<WordFormCheckDto>>
{
    public async Task<Result<WordFormCheckDto>> Handle(CheckWordFormQuery request, CancellationToken cancellationToken)
    {
        var formText = request.FormText.Trim();

        var result = await ai.GenerateJsonAsync<WordFormCheckDto>(
            new AiPrompt(
                AiAssistantPrompts.CheckWordFormSystem(),
                AiAssistantPrompts.CheckWordFormUser(
                    request.BaseWord.Trim(), WordFormType.Normalize(request.FormType)!, formText)),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;
        var correctedText = AiCatalog.TrimToNull(value.CorrectedText);

        // AI sửa thành đúng giá trị người dùng đã nhập nghĩa là giá trị đó đúng.
        var isCorrect = value.IsApplicable
            && (value.IsCorrect || string.Equals(correctedText, formText, StringComparison.OrdinalIgnoreCase));

        return new WordFormCheckDto(
            IsCorrect: isCorrect,
            IsApplicable: value.IsApplicable,
            CorrectedText: isCorrect || !value.IsApplicable ? null : correctedText,
            Explanation: value.Explanation?.Trim() ?? string.Empty);
    }
}

internal sealed class SuggestWordFormsHandler(IAiTextGenerator ai)
    : IRequestHandler<SuggestWordFormsQuery, Result<WordFormSuggestionsDto>>
{
    public async Task<Result<WordFormSuggestionsDto>> Handle(SuggestWordFormsQuery request, CancellationToken cancellationToken)
    {
        var partsOfSpeech = request.PartsOfSpeech is { Count: > 0 }
            ? request.PartsOfSpeech.Select(x => PartOfSpeech.Normalize(x)!).Distinct().ToArray()
            : null;

        var result = await ai.GenerateJsonAsync<WordFormSuggestionsDto>(
            new AiPrompt(
                AiAssistantPrompts.SuggestWordFormsSystem(),
                AiAssistantPrompts.SuggestWordFormsUser(request.Text.Trim(), partsOfSpeech)),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var forms = (result.Value.Forms ?? [])
            .Where(x => x is not null && !string.IsNullOrWhiteSpace(x.FormText))
            .Select(x => x with
            {
                FormType = WordFormType.Normalize(x.FormType)!,
                FormText = x.FormText.Trim(),
                Pronunciations = (x.Pronunciations ?? [])
                    .Where(p => p is not null && !string.IsNullOrWhiteSpace(p.Ipa) && AccentType.Normalize(p.Accent) is not null)
                    .Select(p => p with { Accent = AccentType.Normalize(p.Accent)!, Ipa = p.Ipa.Trim() })
                    .DistinctBy(p => p.Accent)
                    .ToArray()
            })
            // FE đã có dạng gốc; dạng ngoài danh mục thì không lưu được.
            .Where(x => x.FormType is not null && x.FormType != WordFormType.Base)
            .DistinctBy(x => (x.FormType, x.FormText.ToLowerInvariant()))
            .ToArray();

        return new WordFormSuggestionsDto(forms);
    }
}

internal sealed class AskAiHandler(IAiTextGenerator ai)
    : IRequestHandler<AskAiQuery, Result<AiAnswerDto>>
{
    public async Task<Result<AiAnswerDto>> Handle(AskAiQuery request, CancellationToken cancellationToken)
    {
        var currentValue = AiCatalog.TrimToNull(request.Value);

        var result = await ai.GenerateJsonAsync<AiAnswerDto>(
            new AiPrompt(
                AiAssistantPrompts.AskSystem(),
                AiAssistantPrompts.AskUser(
                    request.Question.Trim(),
                    AiCatalog.Normalize(AiAskField.All, request.Field)!,
                    currentValue,
                    AiCatalog.TrimToNull(request.Word),
                    request.Context)),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;
        var answer = value.Answer?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(answer)) return AiErrors.InvalidResponse;
        if (answer.Length > AiAssistantLimits.MaxAnswerLength)
            answer = answer[..(AiAssistantLimits.MaxAnswerLength - 1)].TrimEnd() + "…";

        var suggestedValue = AiCatalog.TrimToNull(value.SuggestedValue);
        if (value.IsOffTopic || string.Equals(suggestedValue, currentValue, StringComparison.Ordinal))
            suggestedValue = null;

        return new AiAnswerDto(answer, suggestedValue, value.IsOffTopic);
    }
}
