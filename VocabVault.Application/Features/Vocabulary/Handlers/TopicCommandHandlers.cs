using MediatR;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Vocabulary.Handlers;

internal sealed class CreateTopicHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<CreateTopicCommand, Result<TopicDto>>
{
    public async Task<Result<TopicDto>> Handle(CreateTopicCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var topics = unitOfWork.Repository<Topic>();
        var topic = Topic.Create(userId, request.Name, request.Description);
        // Không cho trùng cả với chủ đề hệ thống, vì người dùng nhìn thấy hai nhóm trong cùng một danh sách.
        if (await topics.AnyAsync(
                x => x.Slug == topic.Slug && (x.UserId == null || x.UserId == userId), cancellationToken))
            return VocabularyErrors.TopicDuplicate;

        await topics.AddAsync(topic, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return VocabularyMappings.ToDto(topic);
    }
}

internal sealed class UpdateTopicHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<UpdateTopicCommand, Result<TopicDto>>
{
    public async Task<Result<TopicDto>> Handle(UpdateTopicCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var topics = unitOfWork.Repository<Topic>();
        var topic = await topics.FirstOrDefaultAsync(
            x => x.Id == request.TopicId && (x.UserId == null || x.UserId == userId), cancellationToken);
        if (topic is null) return VocabularyErrors.TopicNotFound([request.TopicId]);
        if (topic.IsSystem) return VocabularyErrors.TopicSystemReadOnly;

        var slug = VocabularyText.ToSlug(request.Name);
        if (await topics.AnyAsync(
                x => x.Id != topic.Id && x.Slug == slug && (x.UserId == null || x.UserId == userId), cancellationToken))
            return VocabularyErrors.TopicDuplicate;

        topic.Update(request.Name, request.Description);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return VocabularyMappings.ToDto(topic);
    }
}

internal sealed class DeleteTopicHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<DeleteTopicCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteTopicCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var topics = unitOfWork.Repository<Topic>();
        var topic = await topics.FirstOrDefaultAsync(
            x => x.Id == request.TopicId && (x.UserId == null || x.UserId == userId), cancellationToken);
        if (topic is null) return VocabularyErrors.TopicNotFound([request.TopicId]);
        if (topic.IsSystem) return VocabularyErrors.TopicSystemReadOnly;

        // Khóa ngoại trong DB tự dọn tham chiếu: word_topics bị xóa theo (từ vẫn giữ nguyên),
        // exercise_sessions.TopicId chuyển thành null (lịch sử bài tập vẫn còn).
        topics.Remove(topic);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
