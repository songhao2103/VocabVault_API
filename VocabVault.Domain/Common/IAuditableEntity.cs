namespace VocabVault.Domain.Common;

public interface IAuditableEntity
{
    DateTime CreatedAt { get; }
    Guid? CreatedBy { get; }
    DateTime? UpdatedAt { get; }
    Guid? UpdatedBy { get; }

    void SetCreated(Guid? userId, DateTime utcNow);
    void SetUpdated(Guid? userId, DateTime utcNow);
}
