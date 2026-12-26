using MediatR;
using VocabVault.Application.Features.Dashboard.Dtos;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Dashboard.Queries;

public sealed record GetDashboardStatsQuery : IRequest<Result<DashboardStatsDto>>;

/// <summary>Từ chưa thuộc, thời gian tạo tăng dần (từ thêm lâu nhất trước).</summary>
public sealed record GetDashboardUnlearnedWordsQuery : IRequest<Result<IReadOnlyCollection<WordSummaryDto>>>
{
    public const int MaxLimit = 50;

    public int Limit { get; init; } = 10;
}
