using MediatR;
using VocabVault.Application.Common.Pagination;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Vocabulary.Queries;

/// <summary>
/// Bind từ query string. Danh sách luôn xếp từ chưa thuộc trước, rồi độ phổ biến giảm dần;
/// SortBy (createdAt | text) và SortDirection (asc | desc) xếp các từ cùng nhóm.
/// </summary>
public sealed record GetWordsQuery : IRequest<Result<PagedList<WordSummaryDto>>>
{
    public int PageIndex { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Search { get; init; }
    public Guid? TopicId { get; init; }
    public string? PartOfSpeech { get; init; }
    public int? Popularity { get; init; }
    public bool? IsLearned { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public string SortDirection { get; init; } = "desc";
}

public sealed record GetWordByIdQuery(Guid WordId) : IRequest<Result<WordDetailDto>>;

public sealed record GetTopicsQuery : IRequest<Result<IReadOnlyCollection<TopicDto>>>;
