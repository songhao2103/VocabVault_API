namespace VocabVault.Application.Features.Auth.Dtos;

/// <summary>
/// Cặp token mới sau khi refresh. Tên property giống LoginDto để client xử lý chung.
/// </summary>
public class AuthTokensDto
{
    public string Accesstoken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}
