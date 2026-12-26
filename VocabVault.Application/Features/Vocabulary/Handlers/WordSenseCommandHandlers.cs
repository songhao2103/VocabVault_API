using MediatR;
using VocabVault.Application.Features.Dashboard.Handlers;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Vocabulary.Handlers;

// Mọi thao tác trên entity con đều tải Word aggregate theo (child id + UserId hiện tại),
// nên không thể sửa dữ liệu con của User khác chỉ bằng cách đoán id.

internal sealed class AddWordSenseHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, ICacheService cache)
    : IRequestHandler<AddWordSenseCommand, Result<WordSenseDto>>
{
    public async Task<Result<WordSenseDto>> Handle(AddWordSenseCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateAsync(request.WordId, userId, cancellationToken);
        if (word is null) return VocabularyErrors.WordNotFound;

        var sense = word.AddSense(request.PartOfSpeech, request.VietnameseMeaning, request.EnglishDefinition, request.SenseOrder, request.Note);
        await unitOfWork.Repository<WordSense>().AddAsync(sense, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveDashboardAsync(userId);
        return VocabularyMappings.ToDto(sense);
    }
}

internal sealed class UpdateWordSenseHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, ICacheService cache)
    : IRequestHandler<UpdateWordSenseCommand, Result<WordSenseDto>>
{
    public async Task<Result<WordSenseDto>> Handle(UpdateWordSenseCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateBySenseIdAsync(request.SenseId, userId, cancellationToken);
        var sense = word?.FindSense(request.SenseId);
        if (sense is null) return VocabularyErrors.SenseNotFound;

        sense.Update(request.PartOfSpeech, request.VietnameseMeaning, request.EnglishDefinition,
            request.SenseOrder ?? sense.SenseOrder, request.Note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveDashboardAsync(userId);
        return VocabularyMappings.ToDto(sense);
    }
}

internal sealed class DeleteWordSenseHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, ICacheService cache)
    : IRequestHandler<DeleteWordSenseCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteWordSenseCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateBySenseIdAsync(request.SenseId, userId, cancellationToken);
        var sense = word?.FindSense(request.SenseId);
        if (word is null || sense is null) return VocabularyErrors.SenseNotFound;

        // Examples của Sense bị xóa theo (cascade).
        word.RemoveSense(sense.Id);
        unitOfWork.Repository<WordSense>().Remove(sense);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await cache.RemoveDashboardAsync(userId);
        return true;
    }
}

internal sealed class AddWordExampleHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<AddWordExampleCommand, Result<WordExampleDto>>
{
    public async Task<Result<WordExampleDto>> Handle(AddWordExampleCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateBySenseIdAsync(request.SenseId, userId, cancellationToken);
        var sense = word?.FindSense(request.SenseId);
        if (sense is null) return VocabularyErrors.SenseNotFound;

        var example = sense.AddExample(request.EnglishText, request.VietnameseText, request.Note);
        await unitOfWork.Repository<WordExample>().AddAsync(example, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return VocabularyMappings.ToDto(example);
    }
}

internal sealed class UpdateWordExampleHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<UpdateWordExampleCommand, Result<WordExampleDto>>
{
    public async Task<Result<WordExampleDto>> Handle(UpdateWordExampleCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateByExampleIdAsync(request.ExampleId, userId, cancellationToken);
        var example = word?.FindSenseByExampleId(request.ExampleId)?.FindExample(request.ExampleId);
        if (example is null) return VocabularyErrors.ExampleNotFound;

        example.Update(request.EnglishText, request.VietnameseText, request.Note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return VocabularyMappings.ToDto(example);
    }
}

internal sealed class DeleteWordExampleHandler(IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<DeleteWordExampleCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteWordExampleCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var word = await words.GetOwnedAggregateByExampleIdAsync(request.ExampleId, userId, cancellationToken);
        var sense = word?.FindSenseByExampleId(request.ExampleId);
        var example = sense?.FindExample(request.ExampleId);
        if (sense is null || example is null) return VocabularyErrors.ExampleNotFound;

        sense.RemoveExample(example.Id);
        unitOfWork.Repository<WordExample>().Remove(example);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
