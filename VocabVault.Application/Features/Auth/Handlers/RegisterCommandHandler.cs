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

internal class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<LoginDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenGenerator _tokenGenerator;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public RegisterCommandHandler(IUserRepository userRepository,
                                  ITokenGenerator tokenGenerator,
                                  IRefreshTokenRepository refreshTokenRepository,
                                  IPasswordHasher passwordHasher,
                                  IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _tokenGenerator = tokenGenerator;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<LoginDto>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        Email email;
        try
        {
            email = Email.Create(request.Email);
        }
        catch (ArgumentException)
        {
            return AuthErrors.InvalidEmail;
        }

        string emailValue = email;
        if (await _userRepository.AnyAsync(x => x.Email == emailValue, cancellationToken))
        {
            return AuthErrors.EmailAlreadyExists;
        }

        var user = new User(email, _passwordHasher.Hash(request.Password), null, request.UserName.Trim(), null);
        await _userRepository.AddAsync(user, cancellationToken);

        // Gán role mặc định "User" (nếu seeder đã tạo role này).
        var defaultRole = await _unitOfWork.Repository<Role>()
            .FirstOrDefaultAsync(x => x.Code == RoleCodes.User, cancellationToken);
        if (defaultRole is not null)
        {
            await _unitOfWork.Repository<UserRole>().AddAsync(user.AssignRole(defaultRole.Id), cancellationToken);
        }

        var accessToken = _tokenGenerator.GenerateToken(user);
        var (refreshTokenEntity, plainToken) = RefreshToken.Create(
            user.Id,
            AuthConstants.RefreshTokenExpirationDays,
            request.IpAddress,
            request.UserAgent);

        await _refreshTokenRepository.AddAsync(refreshTokenEntity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<LoginDto>.Success(new LoginDto
        {
            UserInfo = new UserInfoDto
            {
                Avatar = user.Avatar,
                Email = user.Email,
                Id = user.Id,
                IsLocked = user.IsLocked,
                PhoneNumber = user.PhoneNumber,
                UserName = user.UserName
            },
            Accesstoken = accessToken,
            RefreshToken = plainToken,
        });
    }
}
