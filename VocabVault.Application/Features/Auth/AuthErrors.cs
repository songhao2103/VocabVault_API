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

    public static readonly Error InvalidEmail =
        new("Auth.InvalidEmail", "Email không đúng định dạng.", ErrorType.Validation);

    public static readonly Error EmailAlreadyExists =
        new("Auth.EmailAlreadyExists", "Email đã được sử dụng.", ErrorType.Conflict);

    public static readonly Error InvalidGoogleToken =
        new("Auth.InvalidGoogleToken", "Đăng nhập Google không hợp lệ hoặc đã hết hạn.", ErrorType.Unauthorized);

    public static readonly Error GoogleEmailAlreadyExists =
        new("Auth.GoogleEmailAlreadyExists", "Email này đã có tài khoản. Vui lòng đăng nhập bằng mật khẩu.", ErrorType.Conflict);
}
