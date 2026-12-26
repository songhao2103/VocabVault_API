using FluentValidation;
using VocabVault.Application.Features.Vocabulary.Commands;
using VocabVault.Application.Features.Vocabulary.Dtos;
using VocabVault.Domain.Aggregates.Vocabulary;
using static VocabVault.Application.Features.Vocabulary.Validators.VocabularyRules;

namespace VocabVault.Application.Features.Vocabulary.Validators;

// Validator để public vì AddValidatorsFromAssembly mặc định không quét type internal.

public sealed class CreateWordCommandValidator : AbstractValidator<CreateWordCommand>
{
    private const int MaxChildItems = 50;

    public CreateWordCommandValidator()
    {
        WordRules(this, x => x.Text, x => x.Note);
        RuleFor(x => x.Popularity).OptionalPopularity();

        RuleFor(x => x.Senses)
            .Must(x => x is null || x.Count <= MaxChildItems)
            .WithMessage($"Không được gửi quá {MaxChildItems} nghĩa.");
        RuleForEach(x => x.Senses).SetValidator(new CreateWordSenseInputValidator());

        RuleFor(x => x.Forms)
            .Must(x => x is null || x.Count <= MaxChildItems)
            .WithMessage($"Không được gửi quá {MaxChildItems} dạng từ.")
            .Must(x => x is null || x.Count(f => WordFormType.Normalize(f?.FormType) == WordFormType.Base) <= 1)
            .WithMessage("Mỗi từ chỉ có một form Base.");
        RuleForEach(x => x.Forms).SetValidator(new CreateWordFormInputValidator());

        RuleFor(x => x.TopicIds)
            .Must(x => x is null || x.All(id => id != Guid.Empty))
            .WithMessage("TopicIds chứa giá trị không hợp lệ.");
    }
}

public sealed class CreateWordSenseInputValidator : AbstractValidator<CreateWordSenseInput>
{
    public CreateWordSenseInputValidator()
    {
        SenseRules(this, x => x.PartOfSpeech, x => x.VietnameseMeaning, x => x.EnglishDefinition, x => x.SenseOrder, x => x.Note);
        RuleForEach(x => x.Examples).SetValidator(new WordExampleRequestValidator());
    }
}

public sealed class WordExampleRequestValidator : AbstractValidator<WordExampleRequest>
{
    public WordExampleRequestValidator()
    {
        ExampleRules(this, x => x.EnglishText, x => x.VietnameseText, x => x.Note);
    }
}

public sealed class CreateWordFormInputValidator : AbstractValidator<CreateWordFormInput>
{
    public CreateWordFormInputValidator()
    {
        FormRules(this, x => x.FormType, x => x.FormText, x => x.Note);
        RuleForEach(x => x.Pronunciations).SetValidator(new WordPronunciationRequestValidator());
    }
}

public sealed class WordPronunciationRequestValidator : AbstractValidator<WordPronunciationRequest>
{
    public WordPronunciationRequestValidator()
    {
        PronunciationRules(this, x => x.Accent, x => x.Ipa, x => x.AudioUrl, x => x.AudioSource);
    }
}

public sealed class UpdateWordCommandValidator : AbstractValidator<UpdateWordCommand>
{
    public UpdateWordCommandValidator()
    {
        RuleFor(x => x.WordId).RequiredId("WordId");
        WordRules(this, x => x.Text, x => x.Note);
        RuleFor(x => x.Popularity).OptionalPopularity();
    }
}

public sealed class SetWordLearnedCommandValidator : AbstractValidator<SetWordLearnedCommand>
{
    public SetWordLearnedCommandValidator()
    {
        RuleFor(x => x.WordId).RequiredId("WordId");
    }
}

public sealed class AddWordRelationCommandValidator : AbstractValidator<AddWordRelationCommand>
{
    public AddWordRelationCommandValidator()
    {
        RuleFor(x => x.WordId).RequiredId("WordId");
        RuleFor(x => x.TargetWordId)
            .RequiredId("TargetWordId")
            .NotEqual(x => x.WordId).WithMessage("Không thể tạo quan hệ của một từ với chính nó.");
        RuleFor(x => x.RelationType).OneOf("RelationType", WordRelationType.All);
        RuleFor(x => x.Note).OptionalText("Note", NoteMaxLength);
    }
}

public sealed class AssignWordTopicsCommandValidator : AbstractValidator<AssignWordTopicsCommand>
{
    public AssignWordTopicsCommandValidator()
    {
        RuleFor(x => x.WordId).RequiredId("WordId");
        RuleFor(x => x.TopicIds)
            .NotEmpty().WithMessage("TopicIds không được để trống.")
            .Must(x => x is null || x.All(id => id != Guid.Empty)).WithMessage("TopicIds chứa giá trị không hợp lệ.");
    }
}
