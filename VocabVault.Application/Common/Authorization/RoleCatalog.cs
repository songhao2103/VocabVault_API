namespace VocabVault.Application.Common.Authorization;

/// <summary>
/// Các role hệ thống được seeder tạo sẵn.
/// Chỉ SuperAdmin được seeder gán quyền (luôn đủ toàn bộ catalog);
/// quyền của các role còn lại do admin quản lý qua API.
/// </summary>
public static class RoleCatalog
{
    public static IReadOnlyCollection<RoleDefinition> All { get; } =
    [
        new(RoleCodes.SuperAdmin, "Super administrator", "All permissions.", PermissionCatalog.All.Select(x => x.Code).ToArray()),
        new(RoleCodes.Admin, "Administrator", "Administrative permissions.", []),
        new(RoleCodes.User, "User", "Basic user permissions.", [])
    ];
}
