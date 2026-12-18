using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

public class WordSense : AuditableEntity<Guid>
{
    public Guid WordId { get; private set; }
    public string PartOfSpeech { get; private set; } = string.Empty;
    public string VietnameseMeaning { get; private set; } = string.Empty;
    public string? EnglishDefinition { get; private set; }
    public int SenseOrder { get; private set; }
    public string? Note { get; private set; }

    public Word Word { get; private set; } = null!;

    private readonly List<WordExample> _examples = [];
    public IReadOnlyCollection<WordExample> Examples => _examples.AsReadOnly();

    private WordSense() { }

    internal static WordSense Create(
        Guid wordId,
        string partOfSpeech,
        string vietnameseMeaning,
        string? englishDefinition,
        int senseOrder,
        string? note)
    {
        var sense = new WordSense { Id = Guid.NewGuid(), WordId = wordId };
        sense.Update(partOfSpeech, vietnameseMeaning, englishDefinition, senseOrder, note);
        return sense;
    }

    public void Update(
        string partOfSpeech,
        string vietnameseMeaning,
        string? englishDefinition,
        int senseOrder,
        string? note)
    {
        if (senseOrder < 1) throw new ArgumentOutOfRangeException(nameof(senseOrder), "SenseOrder phải lớn hơn 0.");

        PartOfSpeech = VocabularyTypeSet.Require(Vocabulary.PartOfSpeech.All, partOfSpeech, nameof(partOfSpeech));
        VietnameseMeaning = VocabularyText.Require(vietnameseMeaning, nameof(vietnameseMeaning));
        EnglishDefinition = VocabularyText.NormalizeOptional(englishDefinition);
        SenseOrder = senseOrder;
        Note = VocabularyText.NormalizeOptional(note);
    }

    public WordExample AddExample(string englishText, string? vietnameseText, string? note)
    {
        var example = WordExample.Create(Id, englishText, vietnameseText, note);
        _examples.Add(example);
        return example;
    }

    public WordExample? FindExample(Guid exampleId) => _examples.FirstOrDefault(x => x.Id == exampleId);

    public bool RemoveExample(Guid exampleId)
    {
        var example = FindExample(exampleId);
        return example is not null && _examples.Remove(example);
    }
}
