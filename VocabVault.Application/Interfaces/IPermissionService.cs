namespace VocabVault.Application.Interfaces;

public interface IPermissionService
{
    /// <summary>Tập mã quyền hiệu lực (role ∪ quyền trực tiếp) của user. Kết quả được cache.</summary>
    Task<IReadOnlySet<string>> GetPermissionsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Xoá cache quyền của các user; gọi sau khi phân quyền của họ thay đổi.</summary>
    Task InvalidateAsync(IEnumerable<Guid> userIds);

    Task InvalidateAsync(Guid userId) => InvalidateAsync([userId]);
}
