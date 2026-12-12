namespace VocabVault.Domain.Common.Abstractions;

public abstract class AuditableEntity<TKey> : BaseEntity<TKey>, IAuditableEntity
    where TKey : notnull
{
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public Guid? CreatedBy { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void SetCreated(Guid? userId, DateTime utcNow)
    {
        CreatedAt = utcNow;
        CreatedBy = userId;
    }

    public void SetUpdated(Guid? userId, DateTime utcNow)
    {
        UpdatedAt = utcNow;
        UpdatedBy = userId;
    }
}
