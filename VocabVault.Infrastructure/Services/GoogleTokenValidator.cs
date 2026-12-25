using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using VocabVault.Application.Interfaces;
using VocabVault.Infrastructure.Authentication;

namespace VocabVault.Infrastructure.Services;

public class GoogleTokenValidator : IGoogleTokenValidator
{
    private readonly GoogleAuthOptions _authOptions;
    private readonly ILogger<GoogleTokenValidator> _logger;

    public GoogleTokenValidator(IOptions<GoogleAuthOptions> authOptions, ILogger<GoogleTokenValidator> logger)
    {
        _authOptions = authOptions.Value;
        _logger = logger;
    }

    public async Task<GoogleUserInfo?> ValidateAsync(string idToken)
    {
        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, new GoogleJsonWebSignature.ValidationSettings { Audience = _authOptions.ClientIds });

            return new GoogleUserInfo(payload.Subject, payload.Email, payload.EmailVerified, payload.Name, payload.Picture);
        }
        catch (Exception ex) when (ex is InvalidJwtException or FormatException or JsonException)
        {
            _logger.LogInformation("Google ID token không hợp lệ: {Reason}", ex.Message);
            return null;
        }
    }
}
