using FluentValidation;
using VocabVault.Application.Features.Vocabulary.Commands;

namespace VocabVault.Application.Features.Vocabulary.Validators;

public sealed class CreateTopicCommandValidator : AbstractValidator<CreateTopicCommand>
{
    public CreateTopicCommandValidator()
    {
        RuleFor(x => x.Name).RequiredText("Name", VocabularyRules.TopicNameMaxLength);
        RuleFor(x => x.Description).OptionalText("Description", VocabularyRules.TopicDescriptionMaxLength);
    }
}

public sealed class UpdateTopicCommandValidator : AbstractValidator<UpdateTopicCommand>
{
    public UpdateTopicCommandValidator()
    {
        RuleFor(x => x.TopicId).RequiredId("TopicId");
        RuleFor(x => x.Name).RequiredText("Name", VocabularyRules.TopicNameMaxLength);
        RuleFor(x => x.Description).OptionalText("Description", VocabularyRules.TopicDescriptionMaxLength);
    }
}
