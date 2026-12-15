using MediatR;
using Microsoft.Extensions.Logging;
using VocabVault.Application.Features.Auth.Commands;
using VocabVault.Application.Features.Auth.Dtos;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.Auth;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Auth.Handlers;

internal class LoginCommandHandler : IRequestHandler<LoginCommand, Result<LoginDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<LoginCommandHandler> _logger;
    private readonly ITokenGenerator _tokenGenerator;
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public LoginCommandHandler(IUserRepository userRepository,
                                ILogger<LoginCommandHandler> logger,
                                ITokenGenerator tokenGenerator,
                                IRefreshTokenRepository refreshTokenRepository)
    {
        _userRepository = userRepository;
        _logger = logger;
        _tokenGenerator = tokenGenerator;
        _refreshTokenRepository = refreshTokenRepository;
    }

    public async Task<Result<LoginDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var existUser = await _userRepository.FirstOrDefaultAsync(x => x.Email == request.Email);

        if (existUser == null)
        {
            return Result<LoginDto>.Failure(new Error("User.NotFound!", "Không tìm thấy người dùng", ErrorType.NotFound));
        }    


        var accessToken = _tokenGenerator.GenerateToken(existUser);
        var (refreshTokenEntity, plainToken) = RefreshToken.Create(
                existUser.Id,
                expirationDays: 7
                //ipAddress: request.IpAddress,
                //userAgent: request.UserAgent
            );

        await _refreshTokenRepository.AddAsync(
            refreshTokenEntity,
            cancellationToken
        );

        return Result<LoginDto>.Success(new LoginDto
        {
            UserInfo = new UserInfoDto
            {
                Avatar = existUser.Avatar,
                Email = existUser.Email,
                Id = existUser.Id,
                IsLocked = existUser.IsLocked,
                PhoneNumber = existUser.PhoneNumber,
                UserName = existUser.UserName
            },
            Accesstoken = accessToken,
            RefreshToken = plainToken,
        });
    }
}
