namespace VocabVault.Application.Common;

/// <summary>Nơi khai báo mọi cache key, để chỗ ghi và chỗ xoá luôn dùng cùng một key.</summary>
public static class CacheKeys
{
    public static string Permissions(Guid userId) => $"permissions:{userId}";

    public static string DashboardStats(Guid userId) => $"dashboard:stats:{userId}";

    public static string DashboardUnlearnedWords(Guid userId) => $"dashboard:unlearned-words:{userId}";
}
