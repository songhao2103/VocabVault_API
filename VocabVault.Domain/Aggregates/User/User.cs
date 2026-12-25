using VocabVault.Domain.Common.Abstractions;
using VocabVault.Domain.Common.ValueObjects;

namespace VocabVault.Domain.Aggregates.User;

public class User : FullAuditedEntity<Guid>
{
    public Email Email { get; private set; }
    public PhoneNumber? PhoneNumber { get; private set; }
    public string? UserName { get; private set; }
    public string? Avatar { get; private set; }
    public string Password { get; private set; } = string.Empty;
    public bool IsLocked { get; private set; } = false;
    public string? GoogleId { get; private set; }

    private readonly List<UserRole> _userRoles = [];
    private readonly List<UserPermission> _userPermissions = [];
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();
    public IReadOnlyCollection<UserPermission> UserPermissions => _userPermissions.AsReadOnly();


    private User() { }

    public User(Email email, string password, PhoneNumber? phoneNumber, string? userName, string? avatar)
    {
        Email = email;
        PhoneNumber = phoneNumber;
        UserName = userName;
        Avatar = avatar;
        Password = password;
    }
    public static User CreateUserFromGoogle(Email email, string googleId, string? userName, string? avatar)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(googleId);

        return new User
        {
            Email = email,
            GoogleId = googleId,
            UserName = userName,
            Avatar = avatar
        };
    }

    public void LinkGoogle(string googleId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(googleId);

        if (GoogleId is not null && GoogleId != googleId)
            throw new InvalidOperationException("User is already linked to another Google account.");

        GoogleId = googleId;
    }

    public void RemovePassword()
    {
        if (GoogleId is null)
            throw new InvalidOperationException("Cannot remove the only sign-in method.");

        Password = string.Empty;
    }


    public UserRole AssignRole(Guid roleId)
    {
        var userRole = UserRoles.FirstOrDefault(x => x.RoleId == roleId);
        if (userRole is not null) return userRole;
        userRole = UserRole.Create(Id, roleId);
        _userRoles.Add(userRole);
        return userRole;
    }

    public bool RemoveRole(Guid roleId)
    {
        var userRole = _userRoles.FirstOrDefault(x => x.RoleId == roleId);
        return userRole is not null && _userRoles.Remove(userRole);
    }

    public UserPermission AssignPermission(Guid permissionId)
    {
        var userPermission = UserPermissions.FirstOrDefault(x => x.PermissionId == permissionId);
        if (userPermission is not null) return userPermission;
        userPermission = UserPermission.Create(Id, permissionId);
        _userPermissions.Add(userPermission);
        return userPermission;
    }

    public bool RemovePermission(Guid permissionId)
    {
        var userPermission = _userPermissions.FirstOrDefault(x => x.PermissionId == permissionId);
        return userPermission is not null && _userPermissions.Remove(userPermission);
    }

    
}
