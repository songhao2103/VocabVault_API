using MediatR;
using VocabVault.Application.Common.Pagination;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Features.Vocabulary.Queries;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Vocabulary.Handlers;

internal sealed class GetWordsHandler(IWordRepository words, ICurrentUserService currentUser)
    : IRequestHandler<GetWordsQuery, Result<PagedList<WordSummaryDto>>>
{
    public async Task<Result<PagedList<WordSummaryDto>>> Handle(GetWordsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var filter = new WordListFilter(
            userId,
            request.PageIndex,
            request.PageSize,
            string.IsNullOrWhiteSpace(request.Search) ? null : VocabularyText.ToSlug(request.Search),
            request.TopicId,
            PartOfSpeech.Normalize(request.PartOfSpeech),
            request.Popularity,
            request.IsLearned,
            string.Equals(request.SortBy, "text", StringComparison.OrdinalIgnoreCase) ? WordSortField.Text : WordSortField.CreatedAt,
            !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase),
            string.IsNullOrWhiteSpace(request.TimeSort)
                ? null
                : string.Equals(request.TimeSort.Trim(), "desc", StringComparison.OrdinalIgnoreCase));

        var page = await words.GetPagedAsync(filter, cancellationToken);
        return page.Map(VocabularyMappings.ToSummaryDto);
    }
}

internal sealed class GetWordByIdHandler(
    IWordRepository words, IUnitOfWork unitOfWork, ICurrentUserService currentUser, IPronunciationAudioLookup audio)
    : IRequestHandler<GetWordByIdQuery, Result<WordDetailDto>>
{
    public async Task<Result<WordDetailDto>> Handle(GetWordByIdQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;
        return await WordDetailLoader.LoadAsync(words, unitOfWork, audio, request.WordId, userId, cancellationToken);
    }
}

internal sealed class GetTopicsHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
    : IRequestHandler<GetTopicsQuery, Result<IReadOnlyCollection<TopicDto>>>
{
    public async Task<Result<IReadOnlyCollection<TopicDto>>> Handle(GetTopicsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var topics = await unitOfWork.Repository<Topic>()
            .FindAsync(x => x.UserId == null || x.UserId == userId, cancellationToken);
        return topics.OrderBy(x => x.Name).Select(VocabularyMappings.ToDto).ToArray();
    }
}
