namespace VocabVault.Domain.Aggregates.Vocabulary;

public static class PartOfSpeech
{
    public const string Noun = "Noun";
    public const string Verb = "Verb";
    public const string Adjective = "Adjective";
    public const string Adverb = "Adverb";
    public const string Pronoun = "Pronoun";
    public const string Preposition = "Preposition";
    public const string Conjunction = "Conjunction";
    public const string Interjection = "Interjection";
    public const string Determiner = "Determiner";

    public static readonly IReadOnlyList<string> All =
        [Noun, Verb, Adjective, Adverb, Pronoun, Preposition, Conjunction, Interjection, Determiner];

    public static string? Normalize(string? value) => VocabularyTypeSet.Normalize(All, value);
}

public static class WordFormType
{
    public const string Base = "Base";
    public const string ThirdPersonSingular = "ThirdPersonSingular";
    public const string PastSimple = "PastSimple";
    public const string PastParticiple = "PastParticiple";
    public const string PresentParticiple = "PresentParticiple";
    public const string Singular = "Singular";
    public const string Plural = "Plural";
    public const string Positive = "Positive";
    public const string Comparative = "Comparative";
    public const string Superlative = "Superlative";

    public static readonly IReadOnlyList<string> All =
    [
        Base, ThirdPersonSingular, PastSimple, PastParticiple, PresentParticiple,
        Singular, Plural, Positive, Comparative, Superlative
    ];

    public static string? Normalize(string? value) => VocabularyTypeSet.Normalize(All, value);
}

/// <summary>Thang độ phổ biến của từ: 1 (rất hiếm) đến 5 (rất phổ biến).</summary>
public static class WordPopularity
{
    public const int Min = 1;
    public const int Max = 5;

    public static bool IsValid(int value) => value is >= Min and <= Max;
}

public static class AccentType
{
    public const string US = "US";
    public const string UK = "UK";

    public static readonly IReadOnlyList<string> All = [US, UK];

    public static string? Normalize(string? value) => VocabularyTypeSet.Normalize(All, value);
}

public static class WordRelationType
{
    public const string Synonym = "Synonym";
    public const string Antonym = "Antonym";
    public const string Related = "Related";
    public const string Derived = "Derived";
    public const string Variant = "Variant";

    public static readonly IReadOnlyList<string> All = [Synonym, Antonym, Related, Derived, Variant];

    /// <summary>
    /// Quan hệ hai chiều: A-B và B-A là cùng một quan hệ. Derived có hướng (Source phái sinh ra Target).
    /// </summary>
    public static bool IsSymmetric(string relationType) => relationType != Derived;

    public static string? Normalize(string? value) => VocabularyTypeSet.Normalize(All, value);
}

public static class AudioSource
{
    public const string Manual = "Manual";
    public const string ExternalApi = "ExternalApi";
    public const string Generated = "Generated";

    public static readonly IReadOnlyList<string> All = [Manual, ExternalApi, Generated];

    public static string? Normalize(string? value) => VocabularyTypeSet.Normalize(All, value);
}

internal static class VocabularyTypeSet
{
    /// <summary>Trả về giá trị chuẩn (đúng hoa/thường) nếu hợp lệ, ngược lại null.</summary>
    public static string? Normalize(IReadOnlyList<string> values, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return values.FirstOrDefault(x => string.Equals(x, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static string Require(IReadOnlyList<string> values, string? value, string paramName)
        => Normalize(values, value) ?? throw new ArgumentException($"Giá trị '{value}' không hợp lệ.", paramName);
}
