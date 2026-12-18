using MediatR;
using Microsoft.Extensions.Logging;
using VocabVault.Application.Features.Auth.Commands;
using VocabVault.Application.Features.Auth.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Auth;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Auth.Handlers;

internal sealed class RefreshTokenCommandHandler(
    IRefreshTokenRepository refreshTokens,
    IUserRepository users,
    ITokenGenerator tokenGenerator,
    IUnitOfWork unitOfWork,
    ILogger<RefreshTokenCommandHandler> logger)
    : IRequestHandler<RefreshTokenCommand, Result<AuthTokensDto>>
{
    public async Task<Result<AuthTokensDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var current = await refreshTokens.GetByTokenHashAsync(
            RefreshToken.ComputeHash(request.RefreshToken), cancellationToken);

        if (current is null) return AuthErrors.InvalidRefreshToken;

        if (current.IsRevoked)
        {
            // Token đã bị xoay vòng mà vẫn được dùng lại => có thể đã bị đánh cắp.
            // Thu hồi toàn bộ refresh token còn hiệu lực của user, buộc đăng nhập lại.
            if (current.ReplacedByTokenId is not null)
            {
                logger.LogWarning("Phát hiện dùng lại refresh token {TokenId} của user {UserId}", current.Id, current.UserId);
                var active = await refreshTokens.GetActiveByUserIdAsync(current.UserId, cancellationToken);
                foreach (var token in active) token.Revoke(request.IpAddress);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return AuthErrors.InvalidRefreshToken;
        }

        if (current.IsExpired) return AuthErrors.InvalidRefreshToken;

        var user = await users.FirstOrDefaultAsync(x => x.Id == current.UserId, cancellationToken);
        if (user is null || user.IsLocked)
        {
            current.Revoke(request.IpAddress);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return user is null ? AuthErrors.InvalidRefreshToken : AuthErrors.UserLocked;
        }

        var (newToken, plainToken) = RefreshToken.Create(
            user.Id,
            AuthConstants.RefreshTokenExpirationDays,
            request.IpAddress,
            request.UserAgent);

        current.ReplaceWith(newToken.Id, request.IpAddress);
        await refreshTokens.AddAsync(newToken, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthTokensDto
        {
            Accesstoken = tokenGenerator.GenerateToken(user),
            RefreshToken = plainToken
        };
    }
}
