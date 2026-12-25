using MediatR;
using VocabVault.Application.Common.Authorization;
using VocabVault.Application.Features.Auth.Commands;
using VocabVault.Application.Features.Auth.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Auth;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Common.ValueObjects;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Auth.Handlers;

internal class GoogleLoginCommandHandler(
    IGoogleTokenValidator googleTokenValidator,
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    ITokenGenerator tokenGenerator,
    IUnitOfWork unitOfWork) : IRequestHandler<GoogleLoginCommand, Result<LoginDto>>
{
    public async Task<Result<LoginDto>> Handle(GoogleLoginCommand request, CancellationToken cancellationToken)
    {
        // 1. Xác minh token với Google.
        var googleUser = await googleTokenValidator.ValidateAsync(request.IdToken);
        if (googleUser is null || !googleUser.EmailVerified) return AuthErrors.InvalidGoogleToken;

        // 2. Tìm theo GoogleId, không tìm theo email.
        var user = await users.FirstOrDefaultAsync(x => x.GoogleId == googleUser.GoogleId, cancellationToken);

        if (user is null)
        {
            // 3. Email đã thuộc về tài khoản khác: không tự động liên kết.
            string emailValue = googleUser.Email;
            if (await users.AnyAsync(x => x.Email == emailValue, cancellationToken))
                return AuthErrors.GoogleEmailAlreadyExists;

            // 4. Lần đầu đăng nhập: tạo user và gán role mặc định.
            user = await CreateUserAsync(googleUser, cancellationToken);
        }

        if (user.IsLocked) return AuthErrors.UserLocked;

        // 5. Cấp token của hệ thống, giống đăng nhập thường.
        var (refreshToken, plainToken) = RefreshToken.Create(
            user.Id,
            AuthConstants.RefreshTokenExpirationDays,
            request.IpAddress,
            request.UserAgent);

        await refreshTokens.AddAsync(refreshToken, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoginDto
        {
            Accesstoken = tokenGenerator.GenerateToken(user),
            RefreshToken = plainToken,
            UserInfo = new UserInfoDto
            {
                Id = user.Id,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                UserName = user.UserName,
                Avatar = user.Avatar,
                IsLocked = user.IsLocked
            }
        };
    }

    private async Task<User> CreateUserAsync(GoogleUserInfo googleUser, CancellationToken cancellationToken)
    {
        // Cột UserName tối đa 150 ký tự.
        var name = googleUser.Name is { Length: > 150 } ? googleUser.Name[..150] : googleUser.Name;

        var user = User.CreateUserFromGoogle(
            Email.Create(googleUser.Email), googleUser.GoogleId, name, googleUser.Picture);
        await users.AddAsync(user, cancellationToken);

        var defaultRole = await unitOfWork.Repository<Role>()
            .FirstOrDefaultAsync(x => x.Code == RoleCodes.User, cancellationToken);
        if (defaultRole is not null)
            await unitOfWork.Repository<UserRole>().AddAsync(user.AssignRole(defaultRole.Id), cancellationToken);

        return user;
    }
}
