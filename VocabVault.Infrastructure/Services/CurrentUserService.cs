using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.User;

namespace VocabVault.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    public User? GetCurrentUser()
    {
        throw new NotImplementedException();
    }
}
