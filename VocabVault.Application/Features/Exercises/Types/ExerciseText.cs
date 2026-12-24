using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Application.Features.Exercises.Types;

internal static class ExerciseText
{
    public const string Blank = "___";

    private static readonly char[] MeaningSeparators = [',', ';', '/'];

    /// <summary>Bỏ qua hoa/thường, khoảng trắng thừa và kiểu dấu nháy khi so đáp án gõ tay.</summary>
    public static bool IsSameAnswer(string a, string b)
        => string.Equals(NormalizeAnswer(a), NormalizeAnswer(b), StringComparison.OrdinalIgnoreCase);

    private static string NormalizeAnswer(string value)
        => VocabularyText.Normalize(value).Replace('’', '\'').Normalize(NormalizationForm.FormC);

    /// <summary>"miễn cưỡng, bất đắc dĩ" -> tập { "miễn cưỡng", "bất đắc dĩ" }.</summary>
    public static HashSet<string> SplitMeaning(string meaning)
        => meaning.Normalize(NormalizationForm.FormC)
            .Split(MeaningSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => VocabularyText.Normalize(x).ToLowerInvariant())
            .ToHashSet();

    /// <summary>Từ gốc và mọi dạng của từ, không trùng.</summary>
    public static IReadOnlyList<string> AllForms(Word word)
        => word.Forms.Select(x => x.FormText).Prepend(word.Text).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>
    /// Thay từ (hoặc một dạng của từ) trong câu bằng chỗ trống. Trả false nếu câu không chứa từ,
    /// hoặc từ xuất hiện nhiều lần khiến phần còn lại của câu lộ đáp án.
    /// </summary>
    public static bool TryBlank(
        string sentence, IReadOnlyList<string> forms,
        [NotNullWhen(true)] out string? blanked, [NotNullWhen(true)] out string? answer)
    {
        blanked = answer = null;
        var text = VocabularyText.Normalize(sentence);
        if (text.Contains(Blank)) return false;

        // Dạng dài trước để "look up" không bị nhận nhầm thành "look".
        foreach (var form in forms.OrderByDescending(x => x.Length))
        {
            var matches = FindWord(text, form);
            if (matches.Count == 0) continue;
            if (matches.Count > 1) return false;

            var match = matches[0];
            var rest = string.Concat(text.AsSpan(0, match.Index), Blank, text.AsSpan(match.Index + match.Length));
            if (forms.Any(x => FindWord(rest, x).Count > 0)) return false;

            blanked = rest;
            answer = match.Value;
            return true;
        }

        return false;
    }

    public static T PickRandom<T>(IReadOnlyList<T> items) => items[Random.Shared.Next(items.Count)];

    public static T[] Shuffle<T>(IEnumerable<T> items)
    {
        var array = items.ToArray();
        Random.Shared.Shuffle(array);
        return array;
    }

    private static MatchCollection FindWord(string text, string word)
        => Regex.Matches(
            text, $@"(?<![\p{{L}}\p{{N}}_]){Regex.Escape(word)}(?![\p{{L}}\p{{N}}_])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
