using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VocabVault.Application.Interfaces;
using VocabVault.Infrastructure.Persistence;

namespace VocabVault.Infrastructure.Services;

public class PermissionService : IPermissionService
{
    // Lưới an toàn: kể cả khi quên Invalidate ở đâu đó, cache cũng tự hết hạn.
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private readonly ApplicationDbContext _dbContext;
    private readonly IMemoryCache _cache;

    public PermissionService(ApplicationDbContext dbContext, IMemoryCache cache)
    {
        _dbContext = dbContext;
        _cache = cache;
    }

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKey(userId);
        if (_cache.TryGetValue(cacheKey, out IReadOnlySet<string>? cached) && cached is not null)
            return cached;

        // Một query duy nhất: quyền từ role ∪ quyền gán trực tiếp.
        var rolePermissionIds = _dbContext.UserRoles
            .Where(ur => ur.UserId == userId)
            .Join(_dbContext.RolePermissions, ur => ur.RoleId, rp => rp.RoleId, (_, rp) => rp.PermissionId);

        var directPermissionIds = _dbContext.UserPermissions
            .Where(up => up.UserId == userId)
            .Select(up => up.PermissionId);

        var permissionIds = rolePermissionIds.Union(directPermissionIds);

        var codes = await _dbContext.Permissions
            .AsNoTracking()
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => p.Code)
            .ToListAsync(cancellationToken);

        IReadOnlySet<string> permissions = codes.ToHashSet(StringComparer.Ordinal);
        _cache.Set(cacheKey, permissions, CacheDuration);
        return permissions;
    }

    public void Invalidate(IEnumerable<Guid> userIds)
    {
        foreach (var userId in userIds)
            _cache.Remove(CacheKey(userId));
    }

    private static string CacheKey(Guid userId) => $"permissions:{userId}";
}
