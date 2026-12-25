using FluentValidation;
using VocabVault.Application.Features.Auth.Commands;

namespace VocabVault.Application.Features.Auth.Validators;

public class GoogleLoginCommandValidator : AbstractValidator<GoogleLoginCommand>
{
    public GoogleLoginCommandValidator()
    {
        RuleFor(x => x.IdToken)
            .NotEmpty()
                .WithMessage("Google ID token không được để trống.");
    }
}
