using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VocabVault.Application.Common.Pagination;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Infrastructure.Persistence.Repositories;

public class ExerciseRepository : BaseRepository<ExerciseSession>, IExerciseRepository
{
    public ExerciseRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<WordCandidate>> GetCandidatesAsync(
        Guid userId, Guid? topicId, string exerciseType, Expression<Func<Word, bool>> eligibility,
        CancellationToken cancellationToken = default)
    {
        var progress = _context.WordProgress.Where(x => x.ExerciseType == exerciseType);
        return await EligibleWords(userId, topicId, eligibility)
            .GroupJoin(progress, w => w.Id, p => p.WordId, (word, rows) => new { word.Id, rows })
            .SelectMany(x => x.rows.DefaultIfEmpty(), (x, p) => new WordCandidate(
                x.Id,
                p == null ? 0 : p.CorrectCount,
                p == null ? 0 : p.WrongCount,
                p == null ? null : p.LastPracticedAt))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountEligibleAsync(
        Guid userId, Guid? topicId, Expression<Func<Word, bool>> eligibility, CancellationToken cancellationToken = default)
        => EligibleWords(userId, topicId, eligibility).CountAsync(cancellationToken);

    public async Task<IReadOnlyList<Word>> GetWordsAsync(
        Guid userId, IReadOnlyCollection<Guid> wordIds, CancellationToken cancellationToken = default)
        => await _context.Words
            .AsNoTracking()
            .Where(x => x.UserId == userId && wordIds.Contains(x.Id))
            .Include(x => x.Senses).ThenInclude(x => x.Examples)
            .Include(x => x.Forms).ThenInclude(x => x.Pronunciations)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GlossaryEntry>> GetGlossaryAsync(Guid userId, CancellationToken cancellationToken = default)
        => await _context.Words
            .Where(x => x.UserId == userId)
            .SelectMany(x => x.Senses, (w, s) => new GlossaryEntry(w.Id, w.Text, s.PartOfSpeech, s.VietnameseMeaning))
            .ToListAsync(cancellationToken);

    public async Task<PagedList<ExerciseSession>> GetPagedAsync(
        ExerciseSessionFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsNoTracking().Where(x => x.UserId == filter.UserId);
        if (filter.Type is not null) query = query.Where(x => x.Type == filter.Type);
        if (filter.Status is not null) query = query.Where(x => x.Status == filter.Status);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip((filter.PageIndex - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedList<ExerciseSession>(items, filter.PageIndex, filter.PageSize, totalCount);
    }

    public Task<ExerciseSession?> GetOwnedDetailAsync(Guid sessionId, Guid userId, CancellationToken cancellationToken = default)
        => DetailQuery(userId).AsNoTracking().FirstOrDefaultAsync(x => x.Id == sessionId, cancellationToken);

    public Task<ExerciseSession?> GetOwnedDetailByQuestionIdAsync(
        Guid questionId, Guid userId, CancellationToken cancellationToken = default)
        => DetailQuery(userId).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Questions.Any(q => q.Id == questionId), cancellationToken);

    public async Task<ExerciseSession?> GetOwnedForUpdateAsync(
        Guid sessionId, Guid userId, CancellationToken cancellationToken = default)
    {
        // Khóa trước, đọc sau: dữ liệu đọc được luôn gồm thay đổi của request vừa nhả khóa.
        await _context.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM exercise_sessions WHERE "Id" = {sessionId} FOR UPDATE""", cancellationToken);
        return await DetailQuery(userId).FirstOrDefaultAsync(x => x.Id == sessionId, cancellationToken);
    }

    public async Task AddProgressAsync(
        Guid userId, string exerciseType, IReadOnlyCollection<WordProgressDelta> deltas, DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        // Thứ tự cố định để hai transaction cập nhật cùng nhóm từ không khóa chéo nhau.
        foreach (var delta in deltas.OrderBy(x => x.WordId))
        {
            var correct = Math.Max(0, delta.Correct);
            var wrong = Math.Max(0, delta.Wrong);
            var isPractice = correct + wrong > 0;
            await _context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO word_progress ("Id", "UserId", "WordId", "ExerciseType", "CorrectCount", "WrongCount", "LastPracticedAt")
                VALUES ({Guid.NewGuid()}, {userId}, {delta.WordId}, {exerciseType}, {correct}, {wrong}, {utcNow})
                ON CONFLICT ("WordId", "ExerciseType") DO UPDATE SET
                    "CorrectCount" = GREATEST(0, word_progress."CorrectCount" + {delta.Correct}),
                    "WrongCount" = GREATEST(0, word_progress."WrongCount" + {delta.Wrong}),
                    "LastPracticedAt" = CASE WHEN {isPractice} THEN EXCLUDED."LastPracticedAt" ELSE word_progress."LastPracticedAt" END
                """,
                cancellationToken);
        }
    }

    private IQueryable<Word> EligibleWords(Guid userId, Guid? topicId, Expression<Func<Word, bool>> eligibility)
    {
        var query = _context.Words.Where(x => x.UserId == userId);
        if (topicId is { } id) query = query.Where(x => x.WordTopics.Any(t => t.TopicId == id));
        return query.Where(eligibility);
    }

    private IQueryable<ExerciseSession> DetailQuery(Guid userId)
        => _dbSet
            .Where(x => x.UserId == userId)
            .Include(x => x.Questions).ThenInclude(x => x.Words)
            .AsSplitQuery();
}
