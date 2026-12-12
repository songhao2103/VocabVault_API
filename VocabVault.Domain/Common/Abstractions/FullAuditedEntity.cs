namespace VocabVault.Domain.Common.Abstractions;

public abstract class FullAuditedEntity<TKey> : AuditableEntity<TKey>, ISoftDeleteEntity
    where TKey : notnull
{
    public int IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void Restore()
    {
        IsDeleted = 0;
    }

    public void SoftDelete(Guid? userId, DateTime utcNow)
    {
        IsDeleted = 1;
        DeletedAt = utcNow;
        DeletedBy = userId;
    }
}
