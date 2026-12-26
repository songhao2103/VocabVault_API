using FluentValidation;
using VocabVault.Application.Features.Vocabulary.Queries;
using VocabVault.Domain.Aggregates.Vocabulary;
using static VocabVault.Application.Features.Vocabulary.Validators.VocabularyRules;

namespace VocabVault.Application.Features.Vocabulary.Validators;

public sealed class GetWordsQueryValidator : AbstractValidator<GetWordsQuery>
{
    public const int MaxPageSize = 100;
    private static readonly string[] SortFields = ["createdAt", "text"];
    private static readonly string[] SortDirections = ["asc", "desc"];

    public GetWordsQueryValidator()
    {
        RuleFor(x => x.PageIndex).GreaterThanOrEqualTo(1).WithMessage("PageIndex phải lớn hơn hoặc bằng 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage($"PageSize phải từ 1 đến {MaxPageSize}.");
        RuleFor(x => x.Search).OptionalText("Search", WordTextMaxLength);
        RuleFor(x => x.PartOfSpeech).OptionalOneOf("PartOfSpeech", PartOfSpeech.All);
        RuleFor(x => x.Popularity).OptionalPopularity();
        RuleFor(x => x.SortBy).OneOf("SortBy", SortFields);
        RuleFor(x => x.SortDirection).OneOf("SortDirection", SortDirections);
        RuleFor(x => x.TimeSort).OptionalOneOf("TimeSort", SortDirections);
    }
}
