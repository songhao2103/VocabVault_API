using VocabVault.Domain.Common.ValueObjects;

namespace VocabVault.Application.Features.Auth.Dtos;

public class LoginDto
{
    public string Accesstoken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public UserInfoDto UserInfo { get; set; }
}

public class UserInfoDto
{
    public Guid Id { get; set; }
    public Email Email { get; set; }
    public PhoneNumber? PhoneNumber { get; set; }
    public string? UserName { get; set; }
    public string? Avatar { get; set; }
    public bool IsLocked { get; set; }
}