using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VocabVault.Application.Common.Authorization;
using VocabVault.Domain.Aggregates.User;

namespace VocabVault.Infrastructure.Persistence.Seeder;

public sealed class AuthorizationSeeder
{
    private readonly ApplicationDbContext _dbContext;
    private readonly AdminUserOption _adminUser;

    public AuthorizationSeeder(ApplicationDbContext dbContext, IOptions<AdminUserOption> adminUser)
    {
        _dbContext = dbContext;
        _adminUser = adminUser.Value;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var permissionDefinitions = PermissionCatalog.All.ToDictionary(x => x.Code, StringComparer.Ordinal);
        var permissions = await _dbContext.Permissions.ToListAsync(cancellationToken);
        var permissionsByCode = permissions.ToDictionary(x => x.Code, StringComparer.Ordinal);

        foreach (var definition in permissionDefinitions.Values)
        {
            if (!permissionsByCode.TryGetValue(definition.Code, out var permission))
            {
                permission = Permission.Create(definition.Code, definition.Name, definition.Resource, definition.Action, definition.Description);
                await _dbContext.Permissions.AddAsync(permission, cancellationToken);
                permissionsByCode.Add(permission.Code, permission);
            }
            else
            {
                permission.UpdateDefinition(definition.Name, definition.Resource, definition.Action, definition.Description);
            }
        }

        var roles = await _dbContext.Roles.ToListAsync(cancellationToken);
        var rolesByCode = roles.ToDictionary(x => x.Code, StringComparer.Ordinal);
        var roleDefinitions = RoleCatalog.All.ToDictionary(x => x.Code, StringComparer.Ordinal);

        foreach (var definition in roleDefinitions.Values)
        {
            var unknownCodes = definition.PermissionCodes.Where(code => !permissionDefinitions.ContainsKey(code)).ToArray();
            if (unknownCodes.Length > 0)
                throw new InvalidOperationException($"Role '{definition.Code}' references unknown permissions: {string.Join(", ", unknownCodes)}.");

            if (!rolesByCode.TryGetValue(definition.Code, out var role))
            {
                role = Role.Create(definition.Code, definition.Name, definition.Description);
                await _dbContext.Roles.AddAsync(role, cancellationToken);
                rolesByCode.Add(role.Code, role);
            }
            else
            {
                role.UpdateDefinition(definition.Name, definition.Description);
            }
        }

        // Chỉ đồng bộ quyền cho SuperAdmin. Quyền của các role khác do admin quản lý qua API,
        // seeder không thêm cũng không xoá để không ghi đè thay đổi của admin khi deploy lại.
        var superAdmin = rolesByCode[RoleCodes.SuperAdmin];
        await SyncSuperAdminPermissionsAsync(superAdmin, roleDefinitions[RoleCodes.SuperAdmin], permissionsByCode, cancellationToken);

        await EnsureAdminIsSuperAdminAsync(superAdmin, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>SuperAdmin luôn có đúng toàn bộ quyền trong catalog (thêm quyền thiếu, gỡ quyền thừa).</summary>
    private async Task SyncSuperAdminPermissionsAsync(
        Role superAdmin,
        RoleDefinition definition,
        IReadOnlyDictionary<string, Permission> permissionsByCode,
        CancellationToken cancellationToken)
    {
        var desiredPermissionIds = definition.PermissionCodes.Select(code => permissionsByCode[code].Id).ToHashSet();
        var currentLinks = await _dbContext.RolePermissions.Where(x => x.RoleId == superAdmin.Id).ToListAsync(cancellationToken);

        foreach (var link in currentLinks.Where(x => !desiredPermissionIds.Contains(x.PermissionId)))
            _dbContext.RolePermissions.Remove(link);

        foreach (var permissionId in desiredPermissionIds.Where(id => currentLinks.All(x => x.PermissionId != id)))
            await _dbContext.RolePermissions.AddAsync(RolePermission.Create(superAdmin.Id, permissionId), cancellationToken);
    }

    /// <summary>
    /// Tài khoản admin seed từ cấu hình luôn giữ role SuperAdmin,
    /// tránh tình trạng không ai gọi được API phân quyền để gán role.
    /// </summary>
    private async Task EnsureAdminIsSuperAdminAsync(Role superAdmin, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_adminUser.Email)) return;

        var admin = await _dbContext.Users.FirstOrDefaultAsync(x => x.Email == _adminUser.Email, cancellationToken);
        if (admin is null) return;

        var hasRole = await _dbContext.UserRoles.AnyAsync(x => x.UserId == admin.Id && x.RoleId == superAdmin.Id, cancellationToken);
        if (!hasRole)
            await _dbContext.UserRoles.AddAsync(UserRole.Create(admin.Id, superAdmin.Id), cancellationToken);
    }
}
