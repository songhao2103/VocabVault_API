using FluentValidation;
using VocabVault.Application.Features.Vocabulary.Commands;
using static VocabVault.Application.Features.Vocabulary.Validators.VocabularyRules;

namespace VocabVault.Application.Features.Vocabulary.Validators;

public sealed class AddWordSenseCommandValidator : AbstractValidator<AddWordSenseCommand>
{
    public AddWordSenseCommandValidator()
    {
        RuleFor(x => x.WordId).RequiredId("WordId");
        SenseRules(this, x => x.PartOfSpeech, x => x.VietnameseMeaning, x => x.EnglishDefinition, x => x.SenseOrder, x => x.Note);
    }
}

public sealed class UpdateWordSenseCommandValidator : AbstractValidator<UpdateWordSenseCommand>
{
    public UpdateWordSenseCommandValidator()
    {
        RuleFor(x => x.SenseId).RequiredId("SenseId");
        SenseRules(this, x => x.PartOfSpeech, x => x.VietnameseMeaning, x => x.EnglishDefinition, x => x.SenseOrder, x => x.Note);
    }
}

public sealed class AddWordExampleCommandValidator : AbstractValidator<AddWordExampleCommand>
{
    public AddWordExampleCommandValidator()
    {
        RuleFor(x => x.SenseId).RequiredId("SenseId");
        ExampleRules(this, x => x.EnglishText, x => x.VietnameseText, x => x.Note);
    }
}

public sealed class UpdateWordExampleCommandValidator : AbstractValidator<UpdateWordExampleCommand>
{
    public UpdateWordExampleCommandValidator()
    {
        RuleFor(x => x.ExampleId).RequiredId("ExampleId");
        ExampleRules(this, x => x.EnglishText, x => x.VietnameseText, x => x.Note);
    }
}

public sealed class AddWordFormCommandValidator : AbstractValidator<AddWordFormCommand>
{
    public AddWordFormCommandValidator()
    {
        RuleFor(x => x.WordId).RequiredId("WordId");
        FormRules(this, x => x.FormType, x => x.FormText, x => x.Note);
    }
}

public sealed class UpdateWordFormCommandValidator : AbstractValidator<UpdateWordFormCommand>
{
    public UpdateWordFormCommandValidator()
    {
        RuleFor(x => x.FormId).RequiredId("FormId");
        FormRules(this, x => x.FormType, x => x.FormText, x => x.Note);
    }
}

public sealed class AddWordPronunciationCommandValidator : AbstractValidator<AddWordPronunciationCommand>
{
    public AddWordPronunciationCommandValidator()
    {
        RuleFor(x => x.FormId).RequiredId("FormId");
        PronunciationRules(this, x => x.Accent, x => x.Ipa, x => x.AudioUrl, x => x.AudioSource);
    }
}

public sealed class UpdateWordPronunciationCommandValidator : AbstractValidator<UpdateWordPronunciationCommand>
{
    public UpdateWordPronunciationCommandValidator()
    {
        RuleFor(x => x.PronunciationId).RequiredId("PronunciationId");
        PronunciationRules(this, x => x.Accent, x => x.Ipa, x => x.AudioUrl, x => x.AudioSource);
    }
}
