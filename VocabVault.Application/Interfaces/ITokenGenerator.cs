using VocabVault.Domain.Aggregates.User;

namespace VocabVault.Application.Interfaces;

public interface ITokenGenerator
{
    string GenerateToken(User user, IList<string> roles);
}
