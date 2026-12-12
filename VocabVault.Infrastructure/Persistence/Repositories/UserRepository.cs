using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Infrastructure.Persistence.Repositories;

public class UserRepository : BaseRepository<User>, IUserRepository
{
    public UserRepository(ApplicationDbContext context) : base(context)
    {
    }
}
