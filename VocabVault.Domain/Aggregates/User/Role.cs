using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.User;

public class Role : FullAuditedEntity<Guid>
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    private readonly List<UserRole> _userRoles = [];
    private readonly List<RolePermission> _rolePermissions = [];
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();
    public IReadOnlyCollection<RolePermission> RolePermissions => _rolePermissions.AsReadOnly();

    private Role() { }

    public static Role Create(string code, string name, string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new Role { Id = Guid.NewGuid(), Code = code, Name = name, Description = description };
    }

    public void UpdateDefinition(string name, string? description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        Description = description;
    }

    public RolePermission AddPermission(Guid permissionId)
    {
        var rolePermission = RolePermissions.FirstOrDefault(x => x.PermissionId == permissionId);
        if (rolePermission is not null) return rolePermission;
        rolePermission = RolePermission.Create(Id, permissionId);
        _rolePermissions.Add(rolePermission);
        return rolePermission;
    }

    public bool RemovePermission(Guid permissionId)
    {
        var rolePermission = _rolePermissions.FirstOrDefault(x => x.PermissionId == permissionId);
        return rolePermission is not null && _rolePermissions.Remove(rolePermission);
    }
}
