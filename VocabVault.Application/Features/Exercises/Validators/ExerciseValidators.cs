using FluentValidation;
using VocabVault.Application.Features.Exercises.Commands;
using VocabVault.Application.Features.Exercises.Queries;
using VocabVault.Domain.Aggregates.Exercises;

namespace VocabVault.Application.Features.Exercises.Validators;

public sealed class GenerateExerciseCommandValidator : AbstractValidator<GenerateExerciseCommand>
{
    public const int MaxCount = 20;

    public GenerateExerciseCommandValidator()
    {
        RuleFor(x => x.Count).InclusiveBetween(1, MaxCount).WithMessage($"Count phải từ 1 đến {MaxCount}.");
        RuleFor(x => x.Types)
            .Must(x => x is null || x.All(t => ExerciseTypes.Normalize(t) is not null))
            .WithMessage($"Types chỉ nhận: {string.Join(", ", ExerciseTypes.All)}.")
            .Must(x => x is null || x.Distinct(StringComparer.OrdinalIgnoreCase).Count() == x.Count)
            .WithMessage("Types không được trùng nhau.");
    }
}

public sealed class AnswerQuestionCommandValidator : AbstractValidator<AnswerQuestionCommand>
{
    public const int MaxAnswerLength = 1000;
    private const int MaxPairs = 20;

    public AnswerQuestionCommandValidator()
    {
        RuleFor(x => x.Answer)
            .MaximumLength(MaxAnswerLength).WithMessage($"Câu trả lời tối đa {MaxAnswerLength} ký tự.");
        RuleFor(x => x.Pairs)
            .Must(x => x is null || x.Count <= MaxPairs).WithMessage($"Pairs tối đa {MaxPairs} phần tử.")
            .Must(x => x is null || x.All(p => p is { LeftId: not null, RightId: not null }))
            .WithMessage("Mỗi cặp phải có leftId và rightId.");
    }
}

public sealed class GetExerciseSessionsQueryValidator : AbstractValidator<GetExerciseSessionsQuery>
{
    private const int MaxPageSize = 100;

    public GetExerciseSessionsQueryValidator()
    {
        RuleFor(x => x.PageIndex).GreaterThanOrEqualTo(1).WithMessage("PageIndex phải lớn hơn hoặc bằng 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage($"PageSize phải từ 1 đến {MaxPageSize}.");
        RuleFor(x => x.Type)
            .Must(x => string.IsNullOrWhiteSpace(x) || ExerciseTypes.Normalize(x) is not null)
            .WithMessage($"Type chỉ nhận: {string.Join(", ", ExerciseTypes.All)}.");
        RuleFor(x => x.Status)
            .Must(x => string.IsNullOrWhiteSpace(x) || ExerciseStatus.Normalize(x) is not null)
            .WithMessage($"Status chỉ nhận: {string.Join(", ", ExerciseStatus.All)}.");
    }
}
