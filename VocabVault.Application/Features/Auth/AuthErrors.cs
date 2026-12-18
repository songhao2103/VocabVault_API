using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Auth;

internal static class AuthConstants
{
    public const int RefreshTokenExpirationDays = 7;
}

internal static class AuthErrors
{
    // Không phân biệt "sai email" với "sai mật khẩu" để tránh lộ email nào đã đăng ký.
    public static readonly Error InvalidCredentials =
        new("Auth.InvalidCredentials", "Email hoặc mật khẩu không đúng.", ErrorType.Unauthorized);

    public static readonly Error UserLocked =
        new("Auth.UserLocked", "Tài khoản đã bị khóa.", ErrorType.Forbidden);

    public static readonly Error InvalidRefreshToken =
        new("Auth.InvalidRefreshToken", "Refresh token không hợp lệ hoặc đã hết hạn.", ErrorType.Unauthorized);
}
