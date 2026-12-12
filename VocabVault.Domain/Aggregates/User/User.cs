using VocabVault.Domain.Common;

namespace VocabVault.Domain.Aggregates.User;

public class User : FullAuditedEntity<Guid>
{
    public string Email { get; set; }
}
