using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

public class WordPronunciation : AuditableEntity<Guid>
{
    public Guid WordFormId { get; private set; }
    public string Accent { get; private set; } = string.Empty;
    public string Ipa { get; private set; } = string.Empty;
    public string? AudioUrl { get; private set; }
    public string? AudioSource { get; private set; }

    public WordForm WordForm { get; private set; } = null!;

    private WordPronunciation() { }

    internal static WordPronunciation Create(
        Guid wordFormId,
        string accent,
        string ipa,
        string? audioUrl,
        string? audioSource)
    {
        var pronunciation = new WordPronunciation { Id = Guid.NewGuid(), WordFormId = wordFormId };
        pronunciation.Update(accent, ipa, audioUrl, audioSource);
        return pronunciation;
    }

    public void Update(string accent, string ipa, string? audioUrl, string? audioSource)
    {
        Accent = VocabularyTypeSet.Require(AccentType.All, accent, nameof(accent));
        Ipa = VocabularyText.Require(ipa, nameof(ipa));
        AudioUrl = VocabularyText.NormalizeOptional(audioUrl);

        var source = VocabularyText.NormalizeOptional(audioSource);
        AudioSource = source is null
            ? null
            : VocabularyTypeSet.Require(Vocabulary.AudioSource.All, source, nameof(audioSource));
    }
}
