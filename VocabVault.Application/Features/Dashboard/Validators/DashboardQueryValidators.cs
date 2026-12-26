using FluentValidation;
using VocabVault.Application.Features.Dashboard.Queries;

namespace VocabVault.Application.Features.Dashboard.Validators;

public sealed class GetDashboardUnlearnedWordsQueryValidator : AbstractValidator<GetDashboardUnlearnedWordsQuery>
{
    public GetDashboardUnlearnedWordsQueryValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, GetDashboardUnlearnedWordsQuery.MaxLimit)
            .WithMessage($"Limit phải từ 1 đến {GetDashboardUnlearnedWordsQuery.MaxLimit}.");
    }
}
