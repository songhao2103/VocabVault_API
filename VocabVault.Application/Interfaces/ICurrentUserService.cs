using VocabVault.Domain.Aggregates.User;

namespace VocabVault.Application.Interfaces;

public interface ICurrentUserService
{
    public User? GetCurrentUser();

    /// <summary>Id của user đã xác thực (claim "sub" trong JWT); null nếu request chưa xác thực.</summary>
    public Guid? GetCurrentUserId();
}
