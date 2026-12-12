using VocabVault.Domain.Common.Abstractions;
using VocabVault.Domain.Common.ValueObjects;

namespace VocabVault.Domain.Aggregates.User;

public class User : FullAuditedEntity<Guid>
{
    public Email Email { get; private set; }
    public PhoneNumber? PhoneNumber { get; private set; }
    public string? UserName { get; private set; }
    public string? Avatar { get; private set; }
    public string Password { get; private set; } = string.Empty;
    public bool IsLocked { get; private set; } = false;


    public User(Email email, string password, PhoneNumber? phoneNumber, string? userName, string? avatar)
    {
        Email = email;
        PhoneNumber = phoneNumber;
        UserName = userName;
        Avatar = avatar;
        Password = password;
    }
}
