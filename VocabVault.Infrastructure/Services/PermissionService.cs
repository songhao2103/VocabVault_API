
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using VocabVault.Application.Interfaces;
using VocabVault.Infrastructure.Persistence;

namespace VocabVault.Infrastructure.Services;

public class PermissionService(
    ApplicationDbContext dbContext,
    IDistributedCache cache,
    ILogger<PermissionService> logger) : IPermissionService
{
    private static readonly DistributedCacheEntryOptions CacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
    };

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var key = CacheKey(userId);

        // 1. Tìm trong cache
        try
        {
            var json = await cache.GetStringAsync(key, cancellationToken);
            if (json is not null)
                return JsonSerializer.Deserialize<List<string>>(json)!.ToHashSet(StringComparer.Ordinal);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Không đọc được cache quyền, chuyển sang DB.");
        }

        // 2. Không có thì đọc DB (query giữ nguyên)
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
        try
        {
            await cache.SetStringAsync(key, JsonSerializer.Serialize(codes), CacheOptions, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Không ghi được cache quyền.");
        }

        return codes.ToHashSet(StringComparer.Ordinal);
    }

    public void Invalidate(IEnumerable<Guid> userIds)
    {
        foreach (var userId in userIds)
        {
            try
            {
                cache.Remove(CacheKey(userId));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Không xóa được cache quyền của user {UserId}.", userId);
            }
        }
    }

    private static string CacheKey(Guid userId) => $"permissions:{userId}";
}