using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

public class WordExample : AuditableEntity<Guid>
{
    public Guid WordSenseId { get; private set; }
    public string EnglishText { get; private set; } = string.Empty;
    public string? VietnameseText { get; private set; }
    public string? Note { get; private set; }

    public WordSense WordSense { get; private set; } = null!;

    private WordExample() { }

    internal static WordExample Create(Guid wordSenseId, string englishText, string? vietnameseText, string? note)
    {
        var example = new WordExample { Id = Guid.NewGuid(), WordSenseId = wordSenseId };
        example.Update(englishText, vietnameseText, note);
        return example;
    }

    public void Update(string englishText, string? vietnameseText, string? note)
    {
        EnglishText = VocabularyText.Require(englishText, nameof(englishText));
        VietnameseText = VocabularyText.NormalizeOptional(vietnameseText);
        Note = VocabularyText.NormalizeOptional(note);
    }
}
