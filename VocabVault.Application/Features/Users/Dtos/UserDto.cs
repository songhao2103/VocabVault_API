namespace VocabVault.Application.Features.Users.Dtos;

public sealed record UserDto(
    Guid Id,
    string Email,
    string? PhoneNumber,
    string? UserName,
    string? Avatar,
    bool IsLocked);
