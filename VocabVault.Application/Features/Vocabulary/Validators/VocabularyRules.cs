using System.Linq.Expressions;
using FluentValidation;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Application.Features.Vocabulary.Validators;

/// <summary>Rule dùng chung, khớp với giới hạn độ dài trong EF configuration.</summary>
internal static class VocabularyRules
{
    public const int WordTextMaxLength = 200;
    public const int NoteMaxLength = 1000;
    public const int MeaningMaxLength = 500;
    public const int LongTextMaxLength = 1000;
    public const int FormTextMaxLength = 200;
    public const int IpaMaxLength = 200;
    public const int AudioUrlMaxLength = 1000;
    public const int TopicNameMaxLength = 100;
    public const int TopicDescriptionMaxLength = 500;

    public static IRuleBuilderOptions<T, string> RequiredText<T>(this IRuleBuilder<T, string> rule, string name, int maxLength)
        => rule
            .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage($"{name} không được để trống.")
            .Must(x => x is null || x.Trim().Length <= maxLength).WithMessage($"{name} không được vượt quá {maxLength} ký tự.");

    public static IRuleBuilderOptions<T, string?> OptionalText<T>(this IRuleBuilder<T, string?> rule, string name, int maxLength)
        => rule
            .Must(x => x is null || x.Trim().Length <= maxLength).WithMessage($"{name} không được vượt quá {maxLength} ký tự.");

    public static IRuleBuilderOptions<T, string> OneOf<T>(this IRuleBuilder<T, string> rule, string name, IReadOnlyList<string> values)
        => rule
            .Must(x => values.Contains(x?.Trim() ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"{name} phải là một trong: {string.Join(", ", values)}.");

    public static IRuleBuilderOptions<T, string?> OptionalOneOf<T>(this IRuleBuilder<T, string?> rule, string name, IReadOnlyList<string> values)
        => rule
            .Must(x => string.IsNullOrWhiteSpace(x) || values.Contains(x.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage($"{name} phải là một trong: {string.Join(", ", values)}.");

    public static IRuleBuilderOptions<T, string?> OptionalHttpUrl<T>(this IRuleBuilder<T, string?> rule, string name)
        => rule
            .Must(x => string.IsNullOrWhiteSpace(x)
                       || (Uri.TryCreate(x.Trim(), UriKind.Absolute, out var uri)
                           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            .WithMessage($"{name} phải là URL http/https hợp lệ.")
            .OptionalText(name, AudioUrlMaxLength);

    public static IRuleBuilderOptions<T, int?> OptionalSenseOrder<T>(this IRuleBuilder<T, int?> rule)
        => rule.Must(x => x is null || x >= 1).WithMessage("SenseOrder phải lớn hơn hoặc bằng 1.");

    public static IRuleBuilderOptions<T, int?> OptionalPopularity<T>(this IRuleBuilder<T, int?> rule)
        => rule.Must(x => x is null || WordPopularity.IsValid(x.Value))
            .WithMessage($"Popularity phải từ {WordPopularity.Min} đến {WordPopularity.Max}.");

    public static IRuleBuilderOptions<T, Guid> RequiredId<T>(this IRuleBuilder<T, Guid> rule, string name)
        => rule.NotEqual(Guid.Empty).WithMessage($"{name} không hợp lệ.");

    // ---- Nhóm rule theo entity ----

    public static void WordRules<T>(AbstractValidator<T> v,
        Expression<Func<T, string>> text,
        Expression<Func<T, string?>> note)
    {
        v.RuleFor(text).RequiredText("Text", WordTextMaxLength);
        v.RuleFor(note).OptionalText("Note", NoteMaxLength);
    }

    public static void SenseRules<T>(AbstractValidator<T> v,
        Expression<Func<T, string>> partOfSpeech,
        Expression<Func<T, string>> vietnameseMeaning,
        Expression<Func<T, string?>> englishDefinition,
        Expression<Func<T, int?>> senseOrder,
        Expression<Func<T, string?>> note)
    {
        v.RuleFor(partOfSpeech).OneOf("PartOfSpeech", PartOfSpeech.All);
        v.RuleFor(vietnameseMeaning).RequiredText("VietnameseMeaning", MeaningMaxLength);
        v.RuleFor(englishDefinition).OptionalText("EnglishDefinition", LongTextMaxLength);
        v.RuleFor(senseOrder).OptionalSenseOrder();
        v.RuleFor(note).OptionalText("Note", NoteMaxLength);
    }

    public static void ExampleRules<T>(AbstractValidator<T> v,
        Expression<Func<T, string>> englishText,
        Expression<Func<T, string?>> vietnameseText,
        Expression<Func<T, string?>> note)
    {
        v.RuleFor(englishText).RequiredText("EnglishText", LongTextMaxLength);
        v.RuleFor(vietnameseText).OptionalText("VietnameseText", LongTextMaxLength);
        v.RuleFor(note).OptionalText("Note", NoteMaxLength);
    }

    public static void FormRules<T>(AbstractValidator<T> v,
        Expression<Func<T, string>> formType,
        Expression<Func<T, string>> formText,
        Expression<Func<T, string?>> note)
    {
        v.RuleFor(formType).OneOf("FormType", WordFormType.All);
        v.RuleFor(formText).RequiredText("FormText", FormTextMaxLength);
        v.RuleFor(note).OptionalText("Note", NoteMaxLength);
    }

    public static void PronunciationRules<T>(AbstractValidator<T> v,
        Expression<Func<T, string>> accent,
        Expression<Func<T, string>> ipa,
        Expression<Func<T, string?>> audioUrl,
        Expression<Func<T, string?>> audioSource)
    {
        v.RuleFor(accent).OneOf("Accent", AccentType.All);
        v.RuleFor(ipa).RequiredText("IPA", IpaMaxLength);
        v.RuleFor(audioUrl).OptionalHttpUrl("AudioUrl");
        v.RuleFor(audioSource).OptionalOneOf("AudioSource", AudioSource.All);
    }
}
