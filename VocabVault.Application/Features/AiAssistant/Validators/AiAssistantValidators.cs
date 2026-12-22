using FluentValidation;
using VocabVault.Application.Features.AiAssistant.Handlers;
using VocabVault.Application.Features.AiAssistant.Queries;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Application.Features.AiAssistant.Validators;

// Validator để public vì AddValidatorsFromAssembly mặc định không quét type internal.
// Giới hạn độ dài để tránh tốn quota/token của AI.

public sealed class TranslateWordQueryValidator : AbstractValidator<TranslateWordQuery>
{
    public TranslateWordQueryValidator()
    {
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Từ cần dịch không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxWordLength)
            .WithMessage($"Từ cần dịch tối đa {AiAssistantLimits.MaxWordLength} ký tự.");

        RuleFor(x => x.SourceLanguage)
            .Must(x => x is null || AiLanguages.IsSupported(x))
            .WithMessage($"SourceLanguage chỉ nhận: {string.Join(", ", AiLanguages.All)}.");

        RuleFor(x => x.TargetLanguage)
            .Must(x => x is null || AiLanguages.IsSupported(x))
            .WithMessage($"TargetLanguage chỉ nhận: {string.Join(", ", AiLanguages.All)}.");

        RuleFor(x => x)
            .Must(x => AiLanguages.ResolveSource(x.SourceLanguage) != AiLanguages.ResolveTarget(x.TargetLanguage))
            .WithName(nameof(TranslateWordQuery.TargetLanguage))
            .WithMessage("SourceLanguage và TargetLanguage phải khác nhau.");

        RuleFor(x => x.Context)
            .MaximumLength(AiAssistantLimits.MaxSentenceLength)
            .WithMessage($"Câu ngữ cảnh tối đa {AiAssistantLimits.MaxSentenceLength} ký tự.");
    }
}

public sealed class TranslateTextQueryValidator : AbstractValidator<TranslateTextQuery>
{
    public TranslateTextQueryValidator()
    {
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Đoạn văn cần dịch không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxSentenceLength)
            .WithMessage($"Đoạn văn cần dịch tối đa {AiAssistantLimits.MaxSentenceLength} ký tự.");

        RuleFor(x => x.SourceLanguage)
            .Must(x => x is null || AiLanguages.IsSupported(x))
            .WithMessage($"SourceLanguage chỉ nhận: {string.Join(", ", AiLanguages.All)}.");

        RuleFor(x => x.TargetLanguage)
            .Must(x => x is null || AiLanguages.IsSupported(x))
            .WithMessage($"TargetLanguage chỉ nhận: {string.Join(", ", AiLanguages.All)}.");

        RuleFor(x => x)
            .Must(x => AiLanguages.ResolveSource(x.SourceLanguage) != AiLanguages.ResolveTarget(x.TargetLanguage))
            .WithName(nameof(TranslateTextQuery.TargetLanguage))
            .WithMessage("SourceLanguage và TargetLanguage phải khác nhau.");

        RuleFor(x => x.Domain)
            .MaximumLength(AiAssistantLimits.MaxDomainLength)
            .WithMessage($"Lĩnh vực tối đa {AiAssistantLimits.MaxDomainLength} ký tự.");
    }
}

public sealed class QuickLookupQueryValidator : AbstractValidator<QuickLookupQuery>
{
    public QuickLookupQueryValidator()
    {
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Nội dung cần tra không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxSentenceLength)
            .WithMessage($"Nội dung cần tra tối đa {AiAssistantLimits.MaxSentenceLength} ký tự.");

        RuleFor(x => x.Domain)
            .MaximumLength(AiAssistantLimits.MaxDomainLength)
            .WithMessage($"Lĩnh vực tối đa {AiAssistantLimits.MaxDomainLength} ký tự.");
    }
}

public sealed class CheckWordQueryValidator : AbstractValidator<CheckWordQuery>
{
    public CheckWordQueryValidator()
    {
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Từ cần kiểm tra không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxWordLength)
            .WithMessage($"Từ cần kiểm tra tối đa {AiAssistantLimits.MaxWordLength} ký tự.");
    }
}

public sealed class CheckSentenceQueryValidator : AbstractValidator<CheckSentenceQuery>
{
    public CheckSentenceQueryValidator()
    {
        RuleFor(x => x.Sentence)
            .NotEmpty().WithMessage("Câu cần kiểm tra không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxSentenceLength)
            .WithMessage($"Câu cần kiểm tra tối đa {AiAssistantLimits.MaxSentenceLength} ký tự.");

        RuleFor(x => x.TargetWord)
            .MaximumLength(AiAssistantLimits.MaxWordLength)
            .WithMessage($"Từ cần luyện tối đa {AiAssistantLimits.MaxWordLength} ký tự.");
    }
}

public sealed class CheckSenseQueryValidator : AbstractValidator<CheckSenseQuery>
{
    public CheckSenseQueryValidator()
    {
        RuleFor(x => x.Word)
            .NotEmpty().WithMessage("Từ không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxWordLength)
            .WithMessage($"Từ tối đa {AiAssistantLimits.MaxWordLength} ký tự.");

        RuleFor(x => x.PartOfSpeech)
            .NotEmpty().WithMessage("Từ loại không được để trống.")
            .Must(x => PartOfSpeech.Normalize(x) is not null)
            .WithMessage($"PartOfSpeech chỉ nhận: {string.Join(", ", PartOfSpeech.All)}.");

        RuleFor(x => x.VietnameseMeaning)
            .NotEmpty().WithMessage("Nghĩa tiếng Việt không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxMeaningLength)
            .WithMessage($"Nghĩa tiếng Việt tối đa {AiAssistantLimits.MaxMeaningLength} ký tự.");

        RuleFor(x => x.EnglishDefinition)
            .MaximumLength(AiAssistantLimits.MaxDefinitionLength)
            .WithMessage($"Định nghĩa tiếng Anh tối đa {AiAssistantLimits.MaxDefinitionLength} ký tự.");
    }
}

public sealed class CheckTranslationQueryValidator : AbstractValidator<CheckTranslationQuery>
{
    public CheckTranslationQueryValidator()
    {
        RuleFor(x => x.Source)
            .NotEmpty().WithMessage("Câu gốc không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxSentenceLength)
            .WithMessage($"Câu gốc tối đa {AiAssistantLimits.MaxSentenceLength} ký tự.");

        RuleFor(x => x.Translation)
            .NotEmpty().WithMessage("Bản dịch không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxSentenceLength)
            .WithMessage($"Bản dịch tối đa {AiAssistantLimits.MaxSentenceLength} ký tự.");

        RuleFor(x => x.SourceLanguage)
            .Must(x => x is null || AiLanguages.IsSupported(x))
            .WithMessage($"SourceLanguage chỉ nhận: {string.Join(", ", AiLanguages.All)}.");

        RuleFor(x => x.TargetLanguage)
            .Must(x => x is null || AiLanguages.IsSupported(x))
            .WithMessage($"TargetLanguage chỉ nhận: {string.Join(", ", AiLanguages.All)}.");

        RuleFor(x => x)
            .Must(x => AiLanguages.ResolveSource(x.SourceLanguage) != AiLanguages.ResolveTarget(x.TargetLanguage))
            .WithName(nameof(CheckTranslationQuery.TargetLanguage))
            .WithMessage("SourceLanguage và TargetLanguage phải khác nhau.");

        RuleFor(x => x.TargetWord)
            .MaximumLength(AiAssistantLimits.MaxWordLength)
            .WithMessage($"Từ đang học tối đa {AiAssistantLimits.MaxWordLength} ký tự.");

        RuleFor(x => x.TargetMeaning)
            .MaximumLength(AiAssistantLimits.MaxMeaningLength)
            .WithMessage($"Nghĩa đang học tối đa {AiAssistantLimits.MaxMeaningLength} ký tự.");
    }
}

public sealed class CheckWordFormQueryValidator : AbstractValidator<CheckWordFormQuery>
{
    public CheckWordFormQueryValidator()
    {
        RuleFor(x => x.BaseWord)
            .NotEmpty().WithMessage("Từ gốc không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxWordLength)
            .WithMessage($"Từ gốc tối đa {AiAssistantLimits.MaxWordLength} ký tự.");

        RuleFor(x => x.FormType)
            .NotEmpty().WithMessage("Loại dạng từ không được để trống.")
            .Must(x => WordFormType.Normalize(x) is not null)
            .WithMessage($"FormType chỉ nhận: {string.Join(", ", WordFormType.All)}.");

        RuleFor(x => x.FormText)
            .NotEmpty().WithMessage("Dạng từ không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxFormTextLength)
            .WithMessage($"Dạng từ tối đa {AiAssistantLimits.MaxFormTextLength} ký tự.");
    }
}

public sealed class SuggestWordFormsQueryValidator : AbstractValidator<SuggestWordFormsQuery>
{
    public SuggestWordFormsQueryValidator()
    {
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Từ không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxWordLength)
            .WithMessage($"Từ tối đa {AiAssistantLimits.MaxWordLength} ký tự.");

        RuleFor(x => x.PartsOfSpeech)
            .Must(x => x is null || x.All(p => PartOfSpeech.Normalize(p) is not null))
            .WithMessage($"PartsOfSpeech chỉ nhận: {string.Join(", ", PartOfSpeech.All)}.");
    }
}

public sealed class AskAiQueryValidator : AbstractValidator<AskAiQuery>
{
    public AskAiQueryValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("Câu hỏi không được để trống.")
            .MaximumLength(AiAssistantLimits.MaxQuestionLength)
            .WithMessage($"Câu hỏi tối đa {AiAssistantLimits.MaxQuestionLength} ký tự.");

        RuleFor(x => x.Field)
            .NotEmpty().WithMessage("Field không được để trống.")
            .Must(x => AiCatalog.Normalize(AiAskField.All, x) is not null)
            .WithMessage($"Field chỉ nhận: {string.Join(", ", AiAskField.All)}.");

        RuleFor(x => x.Value)
            .MaximumLength(AiAssistantLimits.MaxFieldValueLength)
            .WithMessage($"Giá trị của ô tối đa {AiAssistantLimits.MaxFieldValueLength} ký tự.");

        RuleFor(x => x.Word)
            .MaximumLength(AiAssistantLimits.MaxWordLength)
            .WithMessage($"Từ đang soạn tối đa {AiAssistantLimits.MaxWordLength} ký tự.");

        When(x => x.Context is not null, () =>
        {
            RuleFor(x => x.Context!.PartOfSpeech)
                .MaximumLength(AiAssistantLimits.MaxPartOfSpeechLength)
                .WithMessage($"Context.PartOfSpeech tối đa {AiAssistantLimits.MaxPartOfSpeechLength} ký tự.");
            RuleFor(x => x.Context!.VietnameseMeaning)
                .MaximumLength(AiAssistantLimits.MaxMeaningLength)
                .WithMessage($"Context.VietnameseMeaning tối đa {AiAssistantLimits.MaxMeaningLength} ký tự.");
            RuleFor(x => x.Context!.EnglishDefinition)
                .MaximumLength(AiAssistantLimits.MaxDefinitionLength)
                .WithMessage($"Context.EnglishDefinition tối đa {AiAssistantLimits.MaxDefinitionLength} ký tự.");
            RuleFor(x => x.Context!.ExampleEnglish)
                .MaximumLength(AiAssistantLimits.MaxSentenceLength)
                .WithMessage($"Context.ExampleEnglish tối đa {AiAssistantLimits.MaxSentenceLength} ký tự.");
        });
    }
}
