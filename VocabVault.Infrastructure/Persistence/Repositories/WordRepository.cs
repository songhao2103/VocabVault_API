using Microsoft.EntityFrameworkCore;
using VocabVault.Application.Common.Pagination;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Infrastructure.Persistence.Repositories;

public class WordRepository : BaseRepository<Word>, IWordRepository
{
    public WordRepository(ApplicationDbContext context) : base(context)
    {
    }

    public Task<Word?> GetOwnedAggregateAsync(Guid wordId, Guid userId, CancellationToken cancellationToken = default)
        => AggregateQuery(userId).FirstOrDefaultAsync(x => x.Id == wordId, cancellationToken);

    public Task<Word?> GetOwnedAggregateBySenseIdAsync(Guid senseId, Guid userId, CancellationToken cancellationToken = default)
        => AggregateQuery(userId).FirstOrDefaultAsync(x => x.Senses.Any(s => s.Id == senseId), cancellationToken);

    public Task<Word?> GetOwnedAggregateByExampleIdAsync(Guid exampleId, Guid userId, CancellationToken cancellationToken = default)
        => AggregateQuery(userId).FirstOrDefaultAsync(
            x => x.Senses.Any(s => s.Examples.Any(e => e.Id == exampleId)), cancellationToken);

    public Task<Word?> GetOwnedAggregateByFormIdAsync(Guid formId, Guid userId, CancellationToken cancellationToken = default)
        => AggregateQuery(userId).FirstOrDefaultAsync(x => x.Forms.Any(f => f.Id == formId), cancellationToken);

    public Task<Word?> GetOwnedAggregateByPronunciationIdAsync(Guid pronunciationId, Guid userId, CancellationToken cancellationToken = default)
        => AggregateQuery(userId).FirstOrDefaultAsync(
            x => x.Forms.Any(f => f.Pronunciations.Any(p => p.Id == pronunciationId)), cancellationToken);

    public Task<Word?> GetOwnedDetailAsync(Guid wordId, Guid userId, CancellationToken cancellationToken = default)
        => AggregateQuery(userId)
            .Include(x => x.WordTopics).ThenInclude(x => x.Topic)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == wordId, cancellationToken);

    public Task<Word?> FindOwnedDetailByTextAsync(Guid userId, string slug, string lowerText, CancellationToken cancellationToken = default)
        => AggregateQuery(userId)
            .AsNoTracking()
            .Where(x => x.Slug == slug || x.Forms.Any(f => f.FormText.ToLower() == lowerText))
            .OrderBy(x => x.Slug == slug ? 0 : 1)
            .ThenBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedList<Word>> GetPagedAsync(WordListFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(x => x.UserId == filter.UserId);

        if (!string.IsNullOrEmpty(filter.SearchSlug))
            query = query.Where(x => x.Slug.Contains(filter.SearchSlug));

        if (filter.TopicId is { } topicId)
            query = query.Where(x => x.WordTopics.Any(t => t.TopicId == topicId));

        if (!string.IsNullOrEmpty(filter.PartOfSpeech))
            query = query.Where(x => x.Senses.Any(s => s.PartOfSpeech == filter.PartOfSpeech));

        if (filter.Popularity is { } popularity)
            query = query.Where(x => x.Popularity == popularity);

        if (filter.IsLearned is { } isLearned)
            query = query.Where(x => x.IsLearned == isLearned);

        var totalCount = await query.CountAsync(cancellationToken);

        // PostgreSQL xếp NULL lên đầu khi giảm dần, nên coi từ chưa đánh giá là 0 để đưa xuống cuối nhóm.
        var ordered = query.OrderBy(x => x.IsLearned).ThenByDescending(x => x.Popularity ?? 0);

        query = (filter.TimeDescending, filter.SortBy, filter.Descending) switch
        {
            (false, _, _) => query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id),
            (true, _, _) => query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id),
            (_, WordSortField.Text, false) => ordered.ThenBy(x => x.Slug).ThenBy(x => x.Id),
            (_, WordSortField.Text, true) => ordered.ThenByDescending(x => x.Slug).ThenBy(x => x.Id),
            (_, _, false) => ordered.ThenBy(x => x.CreatedAt).ThenBy(x => x.Id),
            _ => ordered.ThenByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
        };

        var items = await query
            .Skip((filter.PageIndex - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Include(x => x.Senses)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return new PagedList<Word>(items, filter.PageIndex, filter.PageSize, totalCount);
    }

    public async Task<WordCounts> GetCountsAsync(Guid userId, DateTime newSince, CancellationToken cancellationToken = default)
    {
        // GroupBy hằng số để lấy cả ba số trong một query; user chưa có từ nào thì không có group.
        var counts = await _dbSet
            .Where(x => x.UserId == userId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Unlearned = g.Count(x => !x.IsLearned),
                New = g.Count(x => x.CreatedAt >= newSince)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return counts is null ? new WordCounts(0, 0, 0) : new WordCounts(counts.Total, counts.Unlearned, counts.New);
    }

    private IQueryable<Word> AggregateQuery(Guid userId)
        => _dbSet
            .Where(x => x.UserId == userId)
            .Include(x => x.Senses).ThenInclude(x => x.Examples)
            .Include(x => x.Forms).ThenInclude(x => x.Pronunciations)
            .Include(x => x.WordTopics)
            .AsSplitQuery();
}
