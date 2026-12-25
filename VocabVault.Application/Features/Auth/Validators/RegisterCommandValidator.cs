using FluentValidation;
using VocabVault.Application.Features.Auth.Commands;

namespace VocabVault.Application.Features.Auth.Validators;

// Phải public: AddValidatorsFromAssembly mặc định không quét type internal.
public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
                .WithMessage("Email không được để trống.")
            .EmailAddress()
                .WithMessage("Email không đúng định dạng.")
            .MaximumLength(255)
                .WithMessage("Email không được vượt quá 255 ký tự.");

        RuleFor(x => x.UserName)
            .NotEmpty()
                .WithMessage("Tên không được để trống.")
            .MaximumLength(150)
                .WithMessage("Tên không được vượt quá 150 ký tự.");

        RuleFor(x => x.Password)
            .NotEmpty()
                .WithMessage("Mật khẩu không được để trống.")
            .MinimumLength(8)
                .WithMessage("Mật khẩu phải có ít nhất 8 ký tự.");

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty()
                .WithMessage("Vui lòng nhập lại mật khẩu.")
            .Equal(x => x.Password)
                .WithMessage("Mật khẩu nhập lại không khớp.");
    }
}
