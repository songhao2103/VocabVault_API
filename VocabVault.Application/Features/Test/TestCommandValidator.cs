using FluentValidation;

namespace VocabVault.Application.Features.Test;

public class TestCommandValidator : AbstractValidator<TestCommand>
{
    public TestCommandValidator()
    {
        RuleFor(x => x.Age)
            .GreaterThan(0).WithMessage("Age must be greater than 0.")
            .LessThanOrEqualTo(120).WithMessage("Age must be less than or equal to 120.");
    }
}
