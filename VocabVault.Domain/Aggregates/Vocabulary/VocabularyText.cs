using System.Text.RegularExpressions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

public static partial class VocabularyText
{
    /// <summary>Trim và gộp khoảng trắng liên tiếp thành một dấu cách.</summary>
    public static string Normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return WhitespaceRegex().Replace(value.Trim(), " ");
    }

    /// <summary>Chuỗi rỗng hoặc chỉ có khoảng trắng được coi là null.</summary>
    public static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>"  Look   Up " -> "look-up". Dùng để kiểm tra trùng và tìm kiếm.</summary>
    public static string ToSlug(string value)
        => Normalize(value).ToLowerInvariant().Replace(' ', '-');

    public static string Require(string? value, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        return Normalize(value);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
