using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Domain.Aggregates.Exercises;

public static class ExerciseTypes
{
    public const string Flashcard = "Flashcard";
    public const string MeaningChoice = "MeaningChoice";
    public const string MatchPairs = "MatchPairs";
    public const string TypeWord = "TypeWord";
    public const string Dictation = "Dictation";
    public const string WordForm = "WordForm";
    public const string FillBlank = "FillBlank";
    public const string TranslateSentence = "TranslateSentence";
    public const string MakeSentence = "MakeSentence";

    /// <summary>Xếp từ dễ đến khó; phiên trộn dùng thứ tự này để sắp câu hỏi.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Flashcard, MeaningChoice, MatchPairs, TypeWord, Dictation, WordForm,
        FillBlank, TranslateSentence, MakeSentence
    ];

    public static string? Normalize(string? value) => VocabularyTypeSet.Normalize(All, value);
}

public static class ExerciseMode
{
    public const string Single = "Single";
    public const string Mixed = "Mixed";
}

public static class ExerciseStatus
{
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Abandoned = "Abandoned";

    public static readonly IReadOnlyList<string> All = [InProgress, Completed, Abandoned];

    public static string? Normalize(string? value) => VocabularyTypeSet.Normalize(All, value);
}

/// <summary>Nguồn nội dung của câu hỏi: dữ liệu trong sổ từ hoặc câu do AI viết.</summary>
public static class ExerciseSource
{
    public const string Vault = "Vault";
    public const string Ai = "Ai";
}
