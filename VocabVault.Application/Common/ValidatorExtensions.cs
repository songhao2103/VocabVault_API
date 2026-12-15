using FluentValidation;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Common;

public static class ValidatorExtensions
{
    public static IRuleBuilderOptionsConditions<T, string> MustBeValid<T, TValue>(this IRuleBuilder<T, string> rule, Func<string, Result<TValue>> factory)
    {
        return rule.Custom((value, context) =>
        {
            var result = factory(value);
            if (result.IsFailure) context.AddFailure(result.Error!.Message);
        });
    }    
}
