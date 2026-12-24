using System.Linq.Expressions;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Application.Features.Exercises.Handlers;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Exercises.Types;

/// <summary>Chấm chung cho các dạng gõ đáp án: đúng khi trùng một trong AcceptedAnswers.</summary>
internal static class TypedAnswerGrader
{
    public static Task<Result<GradeResult>> GradeAsync(GradingInput input)
    {
        Result<GradeResult> result = string.IsNullOrWhiteSpace(input.Submitted.Answer)
            ? ExerciseErrors.InvalidAnswer("Answer không được để trống.")
            : GradeResult.Of(input.AnswerKey.AcceptedAnswers!.Any(x => ExerciseText.IsSameAnswer(x, input.Submitted.Answer)));
        return Task.FromResult(result);
    }
}

/// <summary>Nhìn nghĩa, gõ từ.</summary>
internal sealed class TypeWordExercise : IExerciseType
{
    public string Type => ExerciseTypes.TypeWord;
    public Expression<Func<Word, bool>> CanUse => w => w.Senses.Any();

    public Task<GenerationResult> GenerateAsync(IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
        => GenerationResult.Of(words.Where(x => x.Senses.Count > 0).Select(word =>
        {
            var sense = ExerciseText.PickRandom(word.Senses.ToArray());
            var asked = ExerciseText.SplitMeaning(sense.VietnameseMeaning);

            // Từ khác trong sổ có đủ mọi nghĩa đang hỏi thì cũng là đáp án đúng.
            var synonyms = context.Glossary
                .Where(x => x.WordId != word.Id && x.PartOfSpeech == sense.PartOfSpeech
                    && asked.IsSubsetOf(ExerciseText.SplitMeaning(x.Meaning)))
                .Select(x => x.Text);

            return new QuestionDraft(
                new TypeWordContent(sense.VietnameseMeaning, sense.PartOfSpeech),
                new AnswerKeyDto
                {
                    AcceptedAnswers = synonyms.Prepend(word.Text).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
                },
                ExerciseSource.Vault,
                [(word.Id, sense.Id)]);
        }));

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
        => TypedAnswerGrader.GradeAsync(input);
}

/// <summary>Nghe, gõ lại từ. Dùng audio riêng của phát âm, chưa có thì dùng audio dùng chung.</summary>
internal sealed class DictationExercise(IUnitOfWork unitOfWork, IPronunciationAudioLookup audio) : IExerciseType
{
    public string Type => ExerciseTypes.Dictation;

    public Expression<Func<Word, bool>> CanUse
    {
        get
        {
            var shared = unitOfWork.Repository<PronunciationAudio>().Query()
                .Where(x => x.Status == PronunciationAudioStatus.Ready);
            // FormText luôn đã gộp khoảng trắng nên chỉ cần ToLower để khớp NormalizedText.
            return w => w.Forms.Any(f => f.Pronunciations.Any(p =>
                p.AudioUrl != null
                || shared.Any(a => a.Accent == p.Accent && a.NormalizedText == f.FormText.ToLower())));
        }
    }

    public async Task<GenerationResult> GenerateAsync(
        IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
    {
        var keys = words
            .SelectMany(w => w.Forms).SelectMany(f => f.Pronunciations.Where(p => p.AudioUrl is null).Select(p => KeyOf(f, p)))
            .Distinct()
            .ToArray();
        var ready = await audio.GetReadyAsync(keys, cancellationToken);

        var drafts = new List<QuestionDraft>();
        foreach (var word in words)
        {
            var choices = word.Forms
                .SelectMany(f => f.Pronunciations.Select(p => (form: f, pronunciation: p, shared: ready.GetValueOrDefault(KeyOf(f, p)))))
                .Where(x => x.pronunciation.AudioUrl is not null || x.shared is not null)
                .ToArray();
            if (choices.Length == 0) continue;

            var (form, pronunciation, sharedAudio) = ExerciseText.PickRandom(choices);
            // Nguồn audio chứa chính từ cần gõ nên chỉ được trả cùng đáp án.
            var attribution = pronunciation.AudioUrl is null
                ? new AudioAttributionDto(sharedAudio!.Author, sharedAudio.License, sharedAudio.LicenseUrl, sharedAudio.SourceUrl)
                : null;

            drafts.Add(new QuestionDraft(
                new DictationContent(pronunciation.AudioUrl ?? sharedAudio!.Url, pronunciation.Accent),
                new AnswerKeyDto { AcceptedAnswers = [form.FormText], AudioAttribution = attribution },
                ExerciseSource.Vault,
                [(word.Id, null)]));
        }

        return new GenerationResult(drafts);
    }

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
        => TypedAnswerGrader.GradeAsync(input);

    private static PronunciationAudioKey KeyOf(WordForm form, WordPronunciation pronunciation)
        => new(PronunciationAudio.NormalizeText(form.FormText), pronunciation.Accent);
}

/// <summary>Chia dạng từ: go + PastSimple -> went.</summary>
internal sealed class WordFormExercise : IExerciseType
{
    // Các dạng này viết giống từ gốc nên hỏi sẽ lộ đáp án.
    private static readonly string[] SameAsBase = [WordFormType.Base, WordFormType.Singular, WordFormType.Positive];

    public string Type => ExerciseTypes.WordForm;
    public Expression<Func<Word, bool>> CanUse => w => w.Forms.Any(f => !SameAsBase.Contains(f.FormType));

    public Task<GenerationResult> GenerateAsync(IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
        => GenerationResult.Of(words.Select(word =>
        {
            var groups = word.Forms.Where(x => !SameAsBase.Contains(x.FormType)).GroupBy(x => x.FormType).ToArray();
            if (groups.Length == 0) return null;

            var group = ExerciseText.PickRandom(groups);
            return new QuestionDraft(
                new WordFormContent(word.Text, group.Key),
                new AnswerKeyDto
                {
                    AcceptedAnswers = group.Select(x => x.FormText).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
                },
                ExerciseSource.Vault,
                [(word.Id, null)]);
        }));

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
        => TypedAnswerGrader.GradeAsync(input);
}
