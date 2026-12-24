using System.Linq.Expressions;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Application.Features.Exercises.Handlers;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Exercises.Types;

/// <summary>Câu chứa đúng một lần từ đang học, đã tách sẵn chỗ trống.</summary>
internal sealed record PracticeSentence(
    Word Word, WordSense Sense, string English, string? Vietnamese, string Blanked, string Answer, string Source);

/// <summary>Lấy câu cho từng từ: ưu tiên ví dụ trong sổ, thiếu mới nhờ AI viết (một lần gọi cho mọi từ).</summary>
internal sealed class PracticeSentenceProvider(IAiTextGenerator ai)
{
    private const int MaxSentenceLength = 300;

    public async Task<(IReadOnlyList<PracticeSentence> Sentences, Error? Error)> GetAsync(
        IReadOnlyList<Word> words, bool requireTranslation, CancellationToken cancellationToken)
    {
        var sentences = new List<PracticeSentence>();
        var missing = new List<(Word Word, WordSense Sense)>();
        foreach (var word in words.Where(x => x.Senses.Count > 0))
        {
            var fromVault = FromExamples(word, requireTranslation);
            if (fromVault is not null) sentences.Add(fromVault);
            else missing.Add((word, ExerciseText.PickRandom(word.Senses.ToArray())));
        }
        if (missing.Count == 0) return (sentences, null);

        var result = await ai.GenerateJsonAsync<AiSentencesDto>(
            new AiPrompt(ExercisePrompts.WriteSentencesSystem(), ExercisePrompts.WriteSentencesUser(missing), Temperature: 0.9),
            cancellationToken);
        if (result.IsFailure) return (sentences, result.Error);

        // Không tin hoàn toàn vào AI: chỉ nhận câu có id hợp lệ và chứa đúng một lần từ đang học.
        foreach (var item in (result.Value.Sentences ?? []).Where(x => x is not null).DistinctBy(x => x.Id))
        {
            if (item.Id < 1 || item.Id > missing.Count) continue;
            if (string.IsNullOrWhiteSpace(item.Sentence) || string.IsNullOrWhiteSpace(item.Translation)) continue;
            if (item.Sentence.Length > MaxSentenceLength || item.Translation.Length > MaxSentenceLength) continue;

            var (word, sense) = missing[item.Id - 1];
            var sentence = Create(word, sense, item.Sentence, item.Translation, ExerciseSource.Ai);
            if (sentence is not null) sentences.Add(sentence);
        }

        return (sentences, null);
    }

    private static PracticeSentence? FromExamples(Word word, bool requireTranslation)
    {
        var usable = word.Senses
            .SelectMany(s => s.Examples
                .Where(e => !requireTranslation || !string.IsNullOrWhiteSpace(e.VietnameseText))
                .Select(e => Create(word, s, e.EnglishText, e.VietnameseText, ExerciseSource.Vault)))
            .OfType<PracticeSentence>()
            .ToArray();
        return usable.Length == 0 ? null : ExerciseText.PickRandom(usable);
    }

    private static PracticeSentence? Create(Word word, WordSense sense, string english, string? vietnamese, string source)
        => ExerciseText.TryBlank(english, ExerciseText.AllForms(word), out var blanked, out var answer)
            ? new PracticeSentence(word, sense, english.Trim(), vietnamese?.Trim(), blanked, answer, source)
            : null;
}

/// <summary>Điền từ còn thiếu vào câu.</summary>
internal sealed class FillBlankExercise(PracticeSentenceProvider provider) : IExerciseType
{
    public string Type => ExerciseTypes.FillBlank;
    public bool RequiresAi => true;
    public Expression<Func<Word, bool>> CanUse => w => w.Senses.Any();

    public async Task<GenerationResult> GenerateAsync(
        IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
    {
        var (sentences, error) = await provider.GetAsync(words, requireTranslation: false, cancellationToken);
        return new GenerationResult(
            sentences.Select(x => new QuestionDraft(
                new FillBlankContent(x.Blanked, x.Sense.VietnameseMeaning, x.Sense.PartOfSpeech),
                new AnswerKeyDto { AcceptedAnswers = [x.Answer], Translation = x.Vietnamese },
                x.Source,
                [(x.Word.Id, x.Sense.Id)])).ToArray(),
            error);
    }

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
        => TypedAnswerGrader.GradeAsync(input);
}

/// <summary>Dịch câu Việt sang Anh, bắt buộc dùng từ đang học.</summary>
internal sealed class TranslateSentenceExercise(PracticeSentenceProvider provider, SentenceGrader grader) : IExerciseType
{
    public string Type => ExerciseTypes.TranslateSentence;
    public bool RequiresAi => true;
    public Expression<Func<Word, bool>> CanUse => w => w.Senses.Any();

    public async Task<GenerationResult> GenerateAsync(
        IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
    {
        var (sentences, error) = await provider.GetAsync(words, requireTranslation: true, cancellationToken);
        return new GenerationResult(
            sentences.Select(x => new QuestionDraft(
                new TranslateSentenceContent(x.Vietnamese!, x.Word.Text, x.Sense.PartOfSpeech, x.Sense.VietnameseMeaning),
                new AnswerKeyDto { SampleAnswer = x.English },
                x.Source,
                [(x.Word.Id, x.Sense.Id)])).ToArray(),
            error);
    }

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
    {
        var content = ExerciseJson.Deserialize<TranslateSentenceContent>(input.Content);
        return grader.GradeAsync(
            input.Submitted.Answer, ExercisePrompts.GradeTranslationSystem(),
            answer => ExercisePrompts.GradeTranslationUser(content, input.AnswerKey.SampleAnswer!, answer),
            cancellationToken);
    }
}

/// <summary>Tự đặt câu với từ cho trước.</summary>
internal sealed class MakeSentenceExercise(SentenceGrader grader) : IExerciseType
{
    public string Type => ExerciseTypes.MakeSentence;
    public bool RequiresAi => true;
    public Expression<Func<Word, bool>> CanUse => w => w.Senses.Any();

    public Task<GenerationResult> GenerateAsync(IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
        => GenerationResult.Of(words.Where(x => x.Senses.Count > 0).Select(word =>
        {
            var sense = ExerciseText.PickRandom(word.Senses.ToArray());
            return new QuestionDraft(
                new MakeSentenceContent(word.Text, sense.PartOfSpeech, sense.VietnameseMeaning),
                new AnswerKeyDto(),
                ExerciseSource.Vault,
                [(word.Id, sense.Id)]);
        }));

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
    {
        var content = ExerciseJson.Deserialize<MakeSentenceContent>(input.Content);
        return grader.GradeAsync(
            input.Submitted.Answer, ExercisePrompts.GradeSentenceSystem(),
            answer => ExercisePrompts.GradeSentenceUser(content, answer),
            cancellationToken);
    }
}

/// <summary>Chấm câu tự viết bằng AI. Đúng khi đạt cả ba tiêu chí: ngữ pháp, nghĩa và cách dùng từ.</summary>
internal sealed class SentenceGrader(IAiTextGenerator ai)
{
    public async Task<Result<GradeResult>> GradeAsync(
        string? answer, string systemPrompt, Func<string, string> buildUserPrompt, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(answer)) return ExerciseErrors.InvalidAnswer("Answer không được để trống.");
        var sentence = answer.Trim();

        var result = await ai.GenerateJsonAsync<ExerciseFeedbackDto>(
            new AiPrompt(systemPrompt, buildUserPrompt(sentence), Temperature: 0), cancellationToken);
        if (result.IsFailure) return result.Error!;

        var value = result.Value;
        var feedback = value with
        {
            CorrectedAnswer = string.IsNullOrWhiteSpace(value.CorrectedAnswer) ? sentence : value.CorrectedAnswer.Trim(),
            Issues = (value.Issues ?? []).Where(x => x is not null).ToArray(),
            Comment = value.Comment?.Trim() ?? string.Empty
        };

        bool[] criteria = [feedback.GrammarCorrect, feedback.MeaningCorrect, feedback.WordUsedCorrectly];
        var passed = criteria.Count(x => x);
        return new GradeResult(passed == criteria.Length, Math.Round((decimal)passed / criteria.Length, 2), feedback);
    }
}
