using MediatR;
using VocabVault.Application.Features.Dashboard.Handlers;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Vocabulary.Handlers;

internal sealed class CreateWordHandler(
    IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, ICacheService cache, IPronunciationAudioLookup audio,
    IAiTextGenerator ai)
    : IRequestHandler<CreateWordCommand, Result<WordDetailDto>>
{
    public async Task<Result<WordDetailDto>> Handle(CreateWordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var slug = VocabularyText.ToSlug(request.Text);
        if (await words.AnyAsync(x => x.UserId == userId && x.Slug == slug, cancellationToken))
            return VocabularyErrors.WordDuplicate;

        var topicIds = (request.TopicIds ?? []).Distinct().ToArray();
        if (topicIds.Length > 0)
        {
            var existing = (await unitOfWork.Repository<Topic>().FindAsync(
                    x => topicIds.Contains(x.Id) && (x.UserId == null || x.UserId == userId), cancellationToken))
                .Select(x => x.Id)
                .ToHashSet();
            var missing = topicIds.Where(id => !existing.Contains(id)).ToArray();
            if (missing.Length > 0) return VocabularyErrors.TopicNotFound(missing);
        }

        // Dựng toàn bộ aggregate trong bộ nhớ rồi lưu bằng một lần SaveChanges (một transaction):
        // nếu bất kỳ phần nào lỗi thì không có dữ liệu nào được ghi.
        var word = Word.Create(userId, request.Text, request.Note);

        foreach (var input in request.Senses ?? [])
        {
            var sense = word.AddSense(input.PartOfSpeech, input.VietnameseMeaning, input.EnglishDefinition, input.SenseOrder, input.Note);
            foreach (var example in input.Examples ?? [])
                sense.AddExample(example.EnglishText, example.VietnameseText, example.Note);
        }

        foreach (var input in request.Forms ?? [])
        {
            var form = word.AddForm(input.FormType, input.FormText, input.Note);
            foreach (var pronunciation in input.Pronunciations ?? [])
            {
                var (audioUrl, audioSource) = audio.DiscardSharedAudio(pronunciation.AudioUrl, pronunciation.AudioSource);
                form.AddPronunciation(pronunciation.Accent, pronunciation.Ipa, audioUrl, audioSource);
            }
        }

        word.EnsureBaseForm();

        foreach (var topicId in topicIds)
            word.AssignTopic(topicId);

        // Gọi AI sau mọi kiểm tra và trước khi ghi DB; AI lỗi thì vẫn lưu từ với Popularity = null.
        word.SetPopularity(request.Popularity ?? await WordPopularityRater.RateAsync(ai, word.Text, cancellationToken));

        await words.AddAsync(word, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveDashboardAsync(userId);

        return await WordDetailLoader.LoadAsync(words, unitOfWork, audio, word.Id, userId, cancellationToken);
    }
}

internal sealed class UpdateWordHandler(
    IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, ICacheService cache, IPronunciationAudioLookup audio,
    IAiTextGenerator ai)
    : IRequestHandler<UpdateWordCommand, Result<WordDetailDto>>
{
    public async Task<Result<WordDetailDto>> Handle(UpdateWordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateAsync(request.WordId, userId, cancellationToken);
        if (word is null) return VocabularyErrors.WordNotFound;

        var slug = VocabularyText.ToSlug(request.Text);
        var textChanged = slug != word.Slug;
        if (textChanged &&
            await words.AnyAsync(x => x.UserId == userId && x.Slug == slug && x.Id != word.Id, cancellationToken))
            return VocabularyErrors.WordDuplicate;

        word.Update(request.Text, request.Note);

        // Không gửi Popularity: giữ giá trị cũ, trừ khi đổi sang từ khác thì giá trị cũ không còn đúng.
        if (request.Popularity is not null)
            word.SetPopularity(request.Popularity);
        else if (textChanged)
            word.SetPopularity(await WordPopularityRater.RateAsync(ai, word.Text, cancellationToken));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveDashboardAsync(userId);

        return await WordDetailLoader.LoadAsync(words, unitOfWork, audio, word.Id, userId, cancellationToken);
    }
}

internal sealed class SetWordLearnedHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, ICacheService cache)
    : IRequestHandler<SetWordLearnedCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SetWordLearnedCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.FirstOrDefaultAsync(x => x.Id == request.WordId && x.UserId == userId, cancellationToken);
        if (word is null) return VocabularyErrors.WordNotFound;

        word.SetLearned(request.IsLearned);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveDashboardAsync(userId);
        return word.IsLearned;
    }
}

internal sealed class DeleteWordHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, ICacheService cache)
    : IRequestHandler<DeleteWordCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteWordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.FirstOrDefaultAsync(x => x.Id == request.WordId && x.UserId == userId, cancellationToken);
        if (word is null) return VocabularyErrors.WordNotFound;

        // Word xóa mềm (AuditableEntityInterceptor); Senses/Forms là một phần aggregate nên giữ nguyên và
        // bị ẩn cùng Word. Quan hệ với từ khác thì xóa hẳn để không còn liên kết treo ở phía từ còn lại.
        var relations = unitOfWork.Repository<WordRelation>();
        relations.RemoveRange(await relations.FindAsync(
            x => x.SourceWordId == word.Id || x.TargetWordId == word.Id, cancellationToken));

        words.Remove(word);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveDashboardAsync(userId);
        return true;
    }
}

internal sealed class AddWordRelationHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<AddWordRelationCommand, Result<WordRelationDto>>
{
    public async Task<Result<WordRelationDto>> Handle(AddWordRelationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var source = await words.FirstOrDefaultAsync(x => x.Id == request.WordId && x.UserId == userId, cancellationToken);
        if (source is null) return VocabularyErrors.WordNotFound;

        var target = await words.FirstOrDefaultAsync(x => x.Id == request.TargetWordId && x.UserId == userId, cancellationToken);
        if (target is null) return VocabularyErrors.TargetWordNotFound;

        var relationType = WordRelationType.Normalize(request.RelationType)!;
        var relations = unitOfWork.Repository<WordRelation>();
        var existing = await relations.FindAsync(
            x => (x.SourceWordId == source.Id && x.TargetWordId == target.Id) ||
                 (x.SourceWordId == target.Id && x.TargetWordId == source.Id),
            cancellationToken);
        if (existing.Any(x => x.IsSameAs(source.Id, target.Id, relationType)))
            return VocabularyErrors.RelationDuplicate;

        var relation = WordRelation.Create(source, target, relationType, request.Note);
        await relations.AddAsync(relation, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return VocabularyMappings.ToDto(relation, source.Id, target.Text);
    }
}

internal sealed class RemoveWordRelationHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<RemoveWordRelationCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RemoveWordRelationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        if (!await words.AnyAsync(x => x.Id == request.WordId && x.UserId == userId, cancellationToken))
            return VocabularyErrors.WordNotFound;

        // Hai từ của một quan hệ luôn cùng chủ sở hữu, nên quyền trên WordId là đủ.
        var relations = unitOfWork.Repository<WordRelation>();
        var relation = await relations.FirstOrDefaultAsync(
            x => x.Id == request.RelationId && (x.SourceWordId == request.WordId || x.TargetWordId == request.WordId),
            cancellationToken);
        if (relation is null) return VocabularyErrors.RelationNotFound;

        relations.Remove(relation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}

internal sealed class AssignWordTopicsHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<AssignWordTopicsCommand, Result<IReadOnlyCollection<TopicDto>>>
{
    public async Task<Result<IReadOnlyCollection<TopicDto>>> Handle(AssignWordTopicsCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateAsync(request.WordId, userId, cancellationToken);
        if (word is null) return VocabularyErrors.WordNotFound;

        var topicIds = request.TopicIds.Distinct().ToArray();
        var topicRepository = unitOfWork.Repository<Topic>();
        var found = (await topicRepository.FindAsync(
                x => topicIds.Contains(x.Id) && (x.UserId == null || x.UserId == userId), cancellationToken))
            .Select(x => x.Id).ToHashSet();
        var missing = topicIds.Where(id => !found.Contains(id)).ToArray();
        if (missing.Length > 0) return VocabularyErrors.TopicNotFound(missing);

        // Topic đã gán thì bỏ qua (idempotent), không tạo liên kết trùng.
        var links = unitOfWork.Repository<WordTopic>();
        foreach (var topicId in topicIds.Where(id => !word.HasTopic(id)))
            await links.AddAsync(word.AssignTopic(topicId), cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var assignedIds = word.WordTopics.Select(x => x.TopicId).ToHashSet();
        var topics = await topicRepository.FindAsync(x => assignedIds.Contains(x.Id), cancellationToken);
        return topics.OrderBy(x => x.Name).Select(VocabularyMappings.ToDto).ToArray();
    }
}

internal sealed class RemoveWordTopicHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<RemoveWordTopicCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RemoveWordTopicCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateAsync(request.WordId, userId, cancellationToken);
        if (word is null) return VocabularyErrors.WordNotFound;

        var link = word.WordTopics.FirstOrDefault(x => x.TopicId == request.TopicId);
        if (link is null) return VocabularyErrors.WordTopicNotAssigned;

        word.RemoveTopic(request.TopicId);
        unitOfWork.Repository<WordTopic>().Remove(link);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
