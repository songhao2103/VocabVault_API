using VocabVault.Domain.Aggregates.User;

namespace VocabVault.Application.Interfaces;

public interface ICurrentUserService
{
    public User? GetCurrentUser();
}
