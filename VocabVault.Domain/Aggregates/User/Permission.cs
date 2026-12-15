using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.User;

public class Permission : FullAuditedEntity<Guid>
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Resource { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    private readonly List<RolePermission> _rolePermissions = [];
    private readonly List<UserPermission> _userPermissions = [];
    public IReadOnlyCollection<RolePermission> RolePermissions => _rolePermissions.AsReadOnly();
    public IReadOnlyCollection<UserPermission> UserPermissions => _userPermissions.AsReadOnly();

    private Permission() { }

    public static Permission Create(string code, string name, string resource, string action, string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        return new Permission
        {
            Id = Guid.NewGuid(), Code = code, Name = name, Resource = resource,
            Action = action, Description = description
        };
    }

    public void UpdateDefinition(string name, string resource, string action, string? description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        Name = name;
        Resource = resource;
        Action = action;
        Description = description;
    }
}
