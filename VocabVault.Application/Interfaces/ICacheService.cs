namespace VocabVault.Application.Interfaces;

/// <summary>
/// Điểm truy cập cache duy nhất của ứng dụng. Cache lỗi không làm hỏng request:
/// đọc lỗi coi như không có dữ liệu, ghi/xoá lỗi chỉ ghi log.
/// </summary>
public interface ICacheService
{
    /// <summary>Trả về null khi không có dữ liệu hoặc không đọc được cache.</summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default) where T : class;

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
