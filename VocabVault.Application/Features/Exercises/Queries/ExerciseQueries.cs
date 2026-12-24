using MediatR;
using VocabVault.Application.Common.Pagination;
using VocabVault.Application.Features.Exercises.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Exercises.Queries;

public sealed record GetExerciseTypesQuery(Guid? TopicId) : IRequest<Result<IReadOnlyList<ExerciseTypeDto>>>;

/// <summary>Bind từ query string.</summary>
public sealed record GetExerciseSessionsQuery : IRequest<Result<PagedList<ExerciseSessionSummaryDto>>>
{
    public int PageIndex { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Type { get; init; }
    public string? Status { get; init; }
}

public sealed record GetExerciseSessionByIdQuery(Guid SessionId) : IRequest<Result<ExerciseSessionDto>>;
