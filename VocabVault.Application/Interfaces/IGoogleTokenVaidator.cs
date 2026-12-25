namespace VocabVault.Application.Interfaces;

public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo?> ValidateAsync(string idToken);
}


/// <param name="GoogleId">Claim "sub": ID cố định của tài khoản Google.</param>
public sealed record GoogleUserInfo(
    string GoogleId, string Email, bool EmailVerified, string? Name, string? Picture);