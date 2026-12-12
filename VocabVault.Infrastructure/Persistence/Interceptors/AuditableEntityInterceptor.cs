using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Interceptors;

internal class AuditableEntityInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _time;

    public AuditableEntityInterceptor(ICurrentUserService currentUser, TimeProvider time)
    {
        _currentUser = currentUser;
        _time = time;
    }


    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var userId = _currentUser.GetCurrentUser()?.Id;

        // 1. Audit: ToList() để tránh lỗi khi state thay đổi trong lúc duyệt
        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>().ToList())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.SetCreated(userId, now);
                    break;
                case EntityState.Modified:
                    entry.Entity.SetUpdated(userId, now);
                    break;
            }
        }

        // 2. Soft delete: làm SAU audit để bản ghi bị xóa không bị ghi thêm UpdatedAt
        foreach (var entry in context.ChangeTracker.Entries<ISoftDeleteEntity>()
                     .Where(e => e.State == EntityState.Deleted)
                     .ToList())
        {
            entry.State = EntityState.Modified;
            entry.Entity.SoftDelete(userId, now);
        }
    }
}
