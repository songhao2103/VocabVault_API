using VocabVault.Application.Common;
using VocabVault.Application.Interfaces;

namespace VocabVault.Application.Features.Dashboard.Handlers;

internal static class DashboardCache
{
    /// <summary>
    /// Số từ mới tự thay đổi theo thời gian dù không có thao tác ghi nào, nên TTL phải ngắn.
    /// </summary>
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Xoá cache dashboard của user; gọi sau SaveChanges ở mọi handler làm thay đổi Word hoặc WordSense.
    /// Không nhận CancellationToken: DB đã lưu xong thì phải xoá cache dù client ngắt kết nối.
    /// </summary>
    public static async Task RemoveDashboardAsync(this ICacheService cache, Guid userId)
    {
        await cache.RemoveAsync(CacheKeys.DashboardStats(userId));
        await cache.RemoveAsync(CacheKeys.DashboardUnlearnedWords(userId));
    }
}
