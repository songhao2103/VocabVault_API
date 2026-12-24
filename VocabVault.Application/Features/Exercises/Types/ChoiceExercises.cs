using System.Linq.Expressions;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Application.Features.Exercises.Handlers;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Exercises.Types;

/// <summary>Lật thẻ; người học tự báo đã nhớ hay chưa.</summary>
internal sealed class FlashcardExercise : IExerciseType
{
    public const string Remembered = "remembered";
    public const string Forgotten = "forgotten";

    public string Type => ExerciseTypes.Flashcard;
    public Expression<Func<Word, bool>> CanUse => w => w.Senses.Any();

    public Task<GenerationResult> GenerateAsync(IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
        => GenerationResult.Of(words.Where(x => x.Senses.Count > 0).Select(word =>
        {
            var sense = ExerciseText.PickRandom(word.Senses.ToArray());
            var example = sense.Examples.FirstOrDefault();
            var ipa = word.GetBaseForm()?.Pronunciations.FirstOrDefault()?.Ipa;
            return new QuestionDraft(
                new FlashcardContent(
                    word.Text, sense.PartOfSpeech, ipa,
                    sense.VietnameseMeaning, sense.EnglishDefinition, example?.EnglishText, example?.VietnameseText),
                new AnswerKeyDto(),
                ExerciseSource.Vault,
                [(word.Id, sense.Id)]);
        }));

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
    {
        Result<GradeResult> result = input.Submitted.Answer?.Trim().ToLowerInvariant() switch
        {
            Remembered => GradeResult.Of(true),
            Forgotten => GradeResult.Of(false),
            _ => ExerciseErrors.InvalidAnswer($"Answer chỉ nhận: {Remembered}, {Forgotten}.")
        };
        return Task.FromResult(result);
    }
}

/// <summary>Nhìn từ, chọn nghĩa. Đáp án nhiễu lấy từ nghĩa của các từ khác trong sổ.</summary>
internal sealed class MeaningChoiceExercise : IExerciseType
{
    private const int MaxDistractors = 3;

    public string Type => ExerciseTypes.MeaningChoice;
    public int MinWords => 2;
    public Expression<Func<Word, bool>> CanUse => w => w.Senses.Any();

    public Task<GenerationResult> GenerateAsync(IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
        => GenerationResult.Of(words.Where(x => x.Senses.Count > 0).Select(word => Create(word, context)));

    private static QuestionDraft? Create(Word word, ExerciseContext context)
    {
        var sense = ExerciseText.PickRandom(word.Senses.ToArray());

        // Loại nghĩa trùng với BẤT KỲ nghĩa nào của từ, nếu không câu hỏi sẽ có hai đáp án đúng.
        var ownMeanings = word.Senses.SelectMany(x => ExerciseText.SplitMeaning(x.VietnameseMeaning)).ToHashSet();
        var distractors = ExerciseText.Shuffle(context.Glossary.Where(x => x.WordId != word.Id))
            .OrderBy(x => x.PartOfSpeech == sense.PartOfSpeech ? 0 : 1)
            .Where(x => !ExerciseText.SplitMeaning(x.Meaning).Overlaps(ownMeanings))
            .Select(x => x.Meaning)
            .DistinctBy(x => x.ToLowerInvariant())
            .Take(MaxDistractors)
            .ToArray();
        if (distractors.Length == 0) return null;

        var options = ExerciseText.Shuffle(distractors.Append(sense.VietnameseMeaning))
            .Select((text, index) => new OptionDto(OptionId(index), text))
            .ToArray();

        return new QuestionDraft(
            new MeaningChoiceContent(word.Text, sense.PartOfSpeech, options),
            new AnswerKeyDto { CorrectOptionId = options.First(x => x.Text == sense.VietnameseMeaning).Id },
            ExerciseSource.Vault,
            [(word.Id, sense.Id)]);
    }

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
    {
        var content = ExerciseJson.Deserialize<MeaningChoiceContent>(input.Content);
        var optionId = input.Submitted.Answer?.Trim();
        Result<GradeResult> result = content.Options.Any(x => x.Id == optionId)
            ? GradeResult.Of(optionId == input.AnswerKey.CorrectOptionId)
            : ExerciseErrors.InvalidAnswer("Answer phải là id của một lựa chọn trong đề.");
        return Task.FromResult(result);
    }

    internal static string OptionId(int index) => ((char)('A' + index)).ToString();
}

/// <summary>Nối từ với nghĩa; mỗi câu gồm 4-5 từ.</summary>
internal sealed class MatchPairsExercise : IExerciseType
{
    private const int MinPairs = 4;
    private const int MaxPairs = 5;

    public string Type => ExerciseTypes.MatchPairs;
    public int WordsPerQuestion => MaxPairs;
    public int MinWords => MinPairs;
    public Expression<Func<Word, bool>> CanUse => w => w.Senses.Any();

    public Task<GenerationResult> GenerateAsync(IReadOnlyList<Word> words, ExerciseContext context, CancellationToken cancellationToken)
        => GenerationResult.Of(Group(words.Where(x => x.Senses.Count > 0).ToArray()).Select(Create));

    /// <summary>Chia đều để không nhóm nào thiếu cặp: 8 từ -> 4 + 4, không phải 5 + 3.</summary>
    private static IEnumerable<Word[]> Group(Word[] words)
    {
        var groups = (int)Math.Ceiling(words.Length / (double)MaxPairs);
        if (groups > 0 && words.Length / groups < MinPairs) groups = words.Length / MaxPairs;
        if (groups == 0 && words.Length >= MinPairs) groups = 1;

        return words
            .Take(groups * MaxPairs)
            .Select((word, index) => (word, index))
            .GroupBy(x => x.index % Math.Max(1, groups), x => x.word)
            .Select(x => x.ToArray());
    }

    private static QuestionDraft? Create(Word[] words)
    {
        if (words.Length < MinPairs) return null;

        var pairs = words.Select(word => (word, sense: ExerciseText.PickRandom(word.Senses.ToArray()))).ToArray();
        var right = ExerciseText.Shuffle(pairs)
            .Select((x, index) => (x.word, option: new OptionDto(MeaningChoiceExercise.OptionId(index), x.sense.VietnameseMeaning)))
            .ToArray();

        // Id bên trái chính là id của từ để chấm được riêng từng từ.
        return new QuestionDraft(
            new MatchPairsContent(
                pairs.Select(x => new OptionDto(x.word.Id.ToString(), x.word.Text)).ToArray(),
                right.Select(x => x.option).ToArray()),
            new AnswerKeyDto
            {
                Pairs = pairs
                    .Select(x => new PairDto(x.word.Id.ToString(), right.First(r => r.word == x.word).option.Id))
                    .ToArray()
            },
            ExerciseSource.Vault,
            pairs.Select(x => (x.word.Id, (Guid?)x.sense.Id)).ToArray());
    }

    public Task<Result<GradeResult>> GradeAsync(GradingInput input, CancellationToken cancellationToken)
        => Task.FromResult(Grade(input));

    private static Result<GradeResult> Grade(GradingInput input)
    {
        var submitted = input.Submitted.Pairs;
        if (submitted is not { Count: > 0 }) return ExerciseErrors.InvalidAnswer("Pairs không được để trống.");

        var content = ExerciseJson.Deserialize<MatchPairsContent>(input.Content);
        var meanings = content.Right.ToDictionary(x => x.Id, x => x.Text);
        if (submitted.Any(x => content.Left.All(l => l.Id != x.LeftId) || !meanings.ContainsKey(x.RightId)))
            return ExerciseErrors.InvalidAnswer("Pairs chứa id không có trong đề.");
        if (submitted.DistinctBy(x => x.LeftId).Count() != submitted.Count
            || submitted.DistinctBy(x => x.RightId).Count() != submitted.Count)
            return ExerciseErrors.InvalidAnswer("Mỗi mục chỉ được nối một lần.");

        // So theo nội dung nghĩa: hai từ cùng nghĩa thì nối chéo nhau vẫn đúng.
        var chosen = submitted.ToDictionary(x => x.LeftId, x => meanings[x.RightId]);
        var results = input.AnswerKey.Pairs!.ToDictionary(
            x => Guid.Parse(x.LeftId),
            x => chosen.TryGetValue(x.LeftId, out var meaning) && ExerciseText.IsSameAnswer(meaning, meanings[x.RightId]));

        var correct = results.Values.Count(x => x);
        return new GradeResult(
            correct == results.Count, Math.Round((decimal)correct / results.Count, 2), WordResults: results);
    }
}
