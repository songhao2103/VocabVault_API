using MediatR;
using VocabVault.Application.Features.Auth.Commands;
using VocabVault.Domain.Aggregates.Auth;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Auth.Handlers;

internal sealed class LogoutCommandHandler(IRefreshTokenRepository refreshTokens, IUnitOfWork unitOfWork)
    : IRequestHandler<LogoutCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var token = await refreshTokens.GetByTokenHashAsync(
            RefreshToken.ComputeHash(request.RefreshToken), cancellationToken);

        // Idempotent: token không tồn tại hoặc đã thu hồi thì vẫn coi như đăng xuất thành công.
        if (token is not null && !token.IsRevoked)
        {
            token.Revoke(request.IpAddress);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return true;
    }
}
