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
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public LoginCommandHandler(IUserRepository userRepository,
                                ILogger<LoginCommandHandler> logger,
                                ITokenGenerator tokenGenerator,
                                IRefreshTokenRepository refreshTokenRepository,
                                IPasswordHasher passwordHasher,
                                IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _logger = logger;
        _tokenGenerator = tokenGenerator;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<LoginDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var existUser = await _userRepository.FirstOrDefaultAsync(x => x.Email == request.Email, cancellationToken);

        if (existUser is null || string.IsNullOrEmpty(existUser.Password)
          || !_passwordHasher.Verify(request.Password, existUser.Password))
        {
            _logger.LogInformation("Đăng nhập thất bại cho email {Email}", request.Email);
            return AuthErrors.InvalidCredentials;
        }

        if (existUser.IsLocked)
        {
            return AuthErrors.UserLocked;
        }

        var accessToken = _tokenGenerator.GenerateToken(existUser);
        var (refreshTokenEntity, plainToken) = RefreshToken.Create(
            existUser.Id,
            AuthConstants.RefreshTokenExpirationDays,
            request.IpAddress,
            request.UserAgent);

        await _refreshTokenRepository.AddAsync(refreshTokenEntity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
