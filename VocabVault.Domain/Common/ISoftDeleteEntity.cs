namespace VocabVault.Domain.Common;

public interface ISoftDeleteEntity
{
    int IsDeleted { get; }
    DateTime? DeletedAt { get; }
    Guid? DeletedBy { get; }

    void SoftDelete(Guid? userId, DateTime utcNow);
    void Restore();
}
