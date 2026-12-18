using FluentValidation;
using VocabVault.Application.Features.Auth.Commands;

namespace VocabVault.Application.Features.Auth.Validators;

internal class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
                .WithMessage("Refresh token không được để trống.");
    }
}

internal class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
                .WithMessage("Refresh token không được để trống.");
    }
}
