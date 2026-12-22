using MediatR;
using VocabVault.Application.Features.AiAssistant.Dtos;
using VocabVault.Application.Features.AiAssistant.Queries;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.AiAssistant.Handlers;

// Handler chỉ dựng prompt và chuẩn hóa kết quả; không biết model hay nhà cung cấp AI nào đứng sau IAiTextGenerator.

internal sealed class TranslateWordHandler(IAiTextGenerator ai)
    : IRequestHandler<TranslateWordQuery, Result<WordTranslationDto>>
{
    public Task<Result<WordTranslationDto>> Handle(TranslateWordQuery request, CancellationToken cancellationToken)
        => AiTranslations.TranslateWordAsync(
            ai, request.Text, request.SourceLanguage, request.TargetLanguage, request.Context, domain: null, cancellationToken);
}

internal sealed class CheckWordHandler(IAiTextGenerator ai)
    : IRequestHandler<CheckWordQuery, Result<WordCheckDto>>
{
    public async Task<Result<WordCheckDto>> Handle(CheckWordQuery request, CancellationToken cancellationToken)
    {
        var result = await ai.GenerateJsonAsync<WordCheckDto>(
            new AiPrompt(AiAssistantPrompts.CheckWordSystem(), AiAssistantPrompts.CheckWordUser(request.Text.Trim())),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;
        return value with
        {
            CorrectedText = value.IsValid || string.IsNullOrWhiteSpace(value.CorrectedText) ? null : value.CorrectedText.Trim(),
            Suggestions = (value.Suggestions ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToArray(),
            PartsOfSpeech = (value.PartsOfSpeech ?? [])
                .Select(x => PartOfSpeech.Normalize(x) ?? x)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToArray(),
            Explanation = value.Explanation ?? string.Empty
        };
    }
}

internal sealed class CheckSentenceHandler(IAiTextGenerator ai)
    : IRequestHandler<CheckSentenceQuery, Result<SentenceCheckDto>>
{
    public async Task<Result<SentenceCheckDto>> Handle(CheckSentenceQuery request, CancellationToken cancellationToken)
    {
        var sentence = request.Sentence.Trim();
        var targetWord = string.IsNullOrWhiteSpace(request.TargetWord) ? null : request.TargetWord.Trim();

        var result = await ai.GenerateJsonAsync<SentenceCheckDto>(
            new AiPrompt(AiAssistantPrompts.CheckSentenceSystem(), AiAssistantPrompts.CheckSentenceUser(sentence, targetWord)),
            cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;
        var issues = (value.Issues ?? []).Where(x => x is not null).ToArray();
        return value with
        {
            IsCorrect = value.IsCorrect && issues.All(x => x.Type == "Style"),
            CorrectedSentence = string.IsNullOrWhiteSpace(value.CorrectedSentence) ? sentence : value.CorrectedSentence.Trim(),
            Issues = issues,
            TargetWordUsedCorrectly = targetWord is null ? null : value.TargetWordUsedCorrectly,
            TargetWordFeedback = targetWord is null ? null : value.TargetWordFeedback,
            Translation = value.Translation ?? string.Empty,
            Feedback = value.Feedback ?? string.Empty
        };
    }
}
