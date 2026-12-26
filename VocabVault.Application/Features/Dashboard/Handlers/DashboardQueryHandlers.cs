using MediatR;
using VocabVault.Application.Common;
using VocabVault.Application.Features.Dashboard.Dtos;
using VocabVault.Application.Features.Dashboard.Queries;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Application.Features.Vocabulary.Handlers;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Dashboard.Handlers;

internal sealed class GetDashboardStatsHandler(
    IWordRepository words, ICurrentUserService currentUser, ICacheService cache, TimeProvider time)
    : IRequestHandler<GetDashboardStatsQuery, Result<DashboardStatsDto>>
{
    private const int NewWordDays = 7;

    public async Task<Result<DashboardStatsDto>> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        var key = CacheKeys.DashboardStats(userId);
        var cached = await cache.GetAsync<DashboardStatsDto>(key, cancellationToken);
        if (cached is not null) return cached;

        var newSince = time.GetUtcNow().UtcDateTime.AddDays(-NewWordDays);
        var counts = await words.GetCountsAsync(userId, newSince, cancellationToken);
        var stats = new DashboardStatsDto(counts.Total, counts.Unlearned, counts.New);

        await cache.SetAsync(key, stats, DashboardCache.Ttl, cancellationToken);
        return stats;
    }
}

internal sealed class GetDashboardUnlearnedWordsHandler(
    IWordRepository words, ICurrentUserService currentUser, ICacheService cache)
    : IRequestHandler<GetDashboardUnlearnedWordsQuery, Result<IReadOnlyCollection<WordSummaryDto>>>
{
    public async Task<Result<IReadOnlyCollection<WordSummaryDto>>> Handle(
        GetDashboardUnlearnedWordsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return VocabularyErrors.Unauthenticated;

        // Luôn cache MaxLimit từ vào một key rồi cắt theo Limit, để khi xoá không phải dò key theo từng Limit.
        var key = CacheKeys.DashboardUnlearnedWords(userId);
        var items = await cache.GetAsync<WordSummaryDto[]>(key, cancellationToken);
        if (items is null)
        {
            var page = await words.GetPagedAsync(
                new WordListFilter(
                    userId,
                    PageIndex: 1,
                    PageSize: GetDashboardUnlearnedWordsQuery.MaxLimit,
                    SearchSlug: null,
                    TopicId: null,
                    PartOfSpeech: null,
                    Popularity: null,
                    IsLearned: false,
                    WordSortField.CreatedAt,
                    Descending: false,
                    TimeDescending: false),
                cancellationToken);
            items = page.Items.Select(VocabularyMappings.ToSummaryDto).ToArray();
            await cache.SetAsync(key, items, DashboardCache.Ttl, cancellationToken);
        }

        return items.Take(request.Limit).ToArray();
    }
}
