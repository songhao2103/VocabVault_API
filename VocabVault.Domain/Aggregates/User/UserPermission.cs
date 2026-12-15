namespace VocabVault.Domain.Aggregates.User;

public class UserPermission
{
    public Guid UserId { get; private set; }
    public Guid PermissionId { get; private set; }
    public User User { get; private set; } = null!;
    public Permission Permission { get; private set; } = null!;

    private UserPermission() { }

    private UserPermission(Guid userId, Guid permissionId)
    {
        UserId = userId;
        PermissionId = permissionId;
    }

    public static UserPermission Create(Guid userId, Guid permissionId) => new(userId, permissionId);
}
