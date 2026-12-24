using MediatR;
using VocabVault.Application.Features.Exercises.Commands;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Application.Features.Exercises.Types;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Exercises.Handlers;

internal sealed class GenerateExerciseHandler(
    IEnumerable<IExerciseType> exerciseTypes,
    IExerciseRepository exercises,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IPermissionService permissions,
    TimeProvider time)
    : IRequestHandler<GenerateExerciseCommand, Result<ExerciseSessionDto>>
{
    public async Task<Result<ExerciseSessionDto>> Handle(GenerateExerciseCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return ExerciseErrors.Unauthenticated;

        var requested = (request.Types ?? []).Select(x => ExerciseTypes.Normalize(x)!).ToArray();
        var canUseAi = await permissions.CanUseAiAsync(userId, cancellationToken);
        var types = exerciseTypes
            .Where(x => requested.Length == 0 ? canUseAi || !x.RequiresAi : requested.Contains(x.Type))
            .ToArray();
        if (!canUseAi && types.Any(x => x.RequiresAi)) return ExerciseErrors.AiPermissionRequired;

        var drafts = await GenerateDraftsAsync(types, userId, request.TopicId, request.Count, cancellationToken);
        if (drafts.IsFailure) return drafts.Error!;

        var session = ExerciseSession.Create(
            userId, requested.Length == 1 ? requested[0] : null, request.TopicId, request.Count);

        // Dễ trước, khó sau; phiên một dạng thì giữ nguyên thứ tự ngẫu nhiên đã chọn.
        foreach (var (type, draft) in drafts.Value.OrderBy(x => DifficultyOf(x.Type)))
            session.AddQuestion(
                type, ExerciseJson.Serialize(draft.Content), ExerciseJson.Serialize(draft.AnswerKey), draft.Source, draft.Words);

        await exercises.AddAsync(session, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ExerciseMappings.ToDto(session);
    }

    private async Task<Result<IReadOnlyList<(string Type, QuestionDraft Draft)>>> GenerateDraftsAsync(
        IExerciseType[] types, Guid userId, Guid? topicId, int count, CancellationToken cancellationToken)
    {
        var utcNow = time.GetUtcNow().UtcDateTime;
        var queues = new Dictionary<string, IReadOnlyList<Guid>>();
        foreach (var type in types)
        {
            var candidates = await exercises.GetCandidatesAsync(userId, topicId, type.Type, type.CanUse, cancellationToken);
            queues[type.Type] = WordPicker.Rank(candidates, count * type.WordsPerQuestion, utcNow);
        }

        var context = new ExerciseContext(await exercises.GetGlossaryAsync(userId, cancellationToken));
        var drafts = new List<(string Type, QuestionDraft Draft)>();
        var usedWords = new HashSet<Guid>();
        var active = ExerciseText.Shuffle(types).ToList();
        Error? lastError = null;

        // Dạng nào sinh thiếu (AI lỗi, thiếu dữ liệu) thì bị loại, vòng sau bù bằng các dạng còn lại.
        // Mỗi vòng hoặc đủ câu, hoặc loại ít nhất một dạng, nên vòng lặp luôn kết thúc.
        while (drafts.Count < count && active.Count > 0)
        {
            var plan = Plan(active, queues, usedWords, count - drafts.Count);
            var words = (await exercises.GetWordsAsync(
                    userId, plan.SelectMany(x => x.WordIds).Distinct().ToArray(), cancellationToken))
                .ToDictionary(x => x.Id);

            foreach (var (type, questionCount, wordIds) in plan)
            {
                var result = await type.GenerateAsync(
                    wordIds.Where(words.ContainsKey).Select(x => words[x]).ToArray(), context, cancellationToken);
                lastError = result.Error ?? lastError;

                var accepted = result.Drafts.Take(questionCount).ToArray();
                drafts.AddRange(accepted.Select(x => (type.Type, x)));
                usedWords.UnionWith(accepted.SelectMany(x => x.Words).Select(x => x.WordId));
                if (accepted.Length < questionCount) active.Remove(type);
            }
        }

        if (drafts.Count == 0) return lastError ?? ExerciseErrors.NotEnoughWords;
        return drafts;
    }

    /// <summary>Chia đều số câu cho các dạng; mỗi từ chỉ xuất hiện trong một câu của phiên.</summary>
    private static IReadOnlyList<(IExerciseType Type, int QuestionCount, List<Guid> WordIds)> Plan(
        IReadOnlyList<IExerciseType> types,
        IReadOnlyDictionary<string, IReadOnlyList<Guid>> queues,
        IReadOnlySet<Guid> usedWords,
        int count)
    {
        var plan = types
            .Select((type, index) => (
                Type: type,
                QuestionCount: count / types.Count + (index < count % types.Count ? 1 : 0),
                WordIds: new List<Guid>()))
            .Where(x => x.QuestionCount > 0)
            .ToArray();

        // Dạng có ít từ phù hợp nhất được chọn trước, tránh bị dạng dễ tính lấy hết từ.
        var taken = new HashSet<Guid>(usedWords);
        foreach (var (type, questionCount, wordIds) in plan.OrderBy(x => queues[x.Type.Type].Count))
        {
            foreach (var wordId in queues[type.Type])
            {
                if (wordIds.Count == questionCount * type.WordsPerQuestion) break;
                if (taken.Add(wordId)) wordIds.Add(wordId);
            }
        }

        return plan;
    }

    private static int DifficultyOf(string type) => ExerciseTypes.All.ToList().IndexOf(type);
}
