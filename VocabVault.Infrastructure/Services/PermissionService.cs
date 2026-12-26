using Microsoft.EntityFrameworkCore;
using VocabVault.Application.Common;
using VocabVault.Application.Interfaces;
using VocabVault.Infrastructure.Persistence;

namespace VocabVault.Infrastructure.Services;

public class PermissionService(ApplicationDbContext dbContext, ICacheService cache) : IPermissionService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var key = CacheKeys.Permissions(userId);

        // 1. Tìm trong cache
        var cached = await cache.GetAsync<List<string>>(key, cancellationToken);
        if (cached is not null)
            return cached.ToHashSet(StringComparer.Ordinal);

        // 2. Không có thì đọc DB
        var rolePermissionIds = dbContext.UserRoles
            .Where(ur => ur.UserId == userId)
            .Join(dbContext.RolePermissions, ur => ur.RoleId, rp => rp.RoleId, (_, rp) => rp.PermissionId);

        var directPermissionIds = dbContext.UserPermissions
            .Where(up => up.UserId == userId)
            .Select(up => up.PermissionId);

        var permissionIds = rolePermissionIds.Union(directPermissionIds);

        var codes = await dbContext.Permissions
            .AsNoTracking()
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => p.Code)
            .ToListAsync(cancellationToken);

        // 3. Lưu lại cho lần sau
        await cache.SetAsync(key, codes, CacheTtl, cancellationToken);

        return codes.ToHashSet(StringComparer.Ordinal);
    }

    public async Task InvalidateAsync(IEnumerable<Guid> userIds)
    {
        // Không nhận CancellationToken: DB đã lưu xong thì phải xoá cache dù client ngắt kết nối.
        foreach (var userId in userIds)
            await cache.RemoveAsync(CacheKeys.Permissions(userId));
    }
}
