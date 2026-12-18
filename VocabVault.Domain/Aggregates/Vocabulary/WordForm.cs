using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

/// <summary>
/// Dạng hình thái của Word (read/reads/reading...). Cùng FormText có thể xuất hiện
/// ở nhiều FormType khác nhau, ví dụ "read" là Base, PastSimple và PastParticiple.
/// </summary>
public class WordForm : AuditableEntity<Guid>
{
    public Guid WordId { get; private set; }
    public string FormType { get; private set; } = string.Empty;
    public string FormText { get; private set; } = string.Empty;
    public string? Note { get; private set; }

    public Word Word { get; private set; } = null!;

    private readonly List<WordPronunciation> _pronunciations = [];
    public IReadOnlyCollection<WordPronunciation> Pronunciations => _pronunciations.AsReadOnly();

    private WordForm() { }

    internal static WordForm Create(Guid wordId, string formType, string formText, string? note)
    {
        var form = new WordForm { Id = Guid.NewGuid(), WordId = wordId };
        form.Update(formType, formText, note);
        return form;
    }

    // Kiểm tra form Base duy nhất được thực hiện ở Word.UpdateForm.
    internal void Update(string formType, string formText, string? note)
    {
        FormType = VocabularyTypeSet.Require(WordFormType.All, formType, nameof(formType));
        FormText = VocabularyText.Require(formText, nameof(formText));
        Note = VocabularyText.NormalizeOptional(note);
    }

    public WordPronunciation AddPronunciation(string accent, string ipa, string? audioUrl, string? audioSource)
    {
        var pronunciation = WordPronunciation.Create(Id, accent, ipa, audioUrl, audioSource);
        _pronunciations.Add(pronunciation);
        return pronunciation;
    }

    public WordPronunciation? FindPronunciation(Guid pronunciationId)
        => _pronunciations.FirstOrDefault(x => x.Id == pronunciationId);

    public bool RemovePronunciation(Guid pronunciationId)
    {
        var pronunciation = FindPronunciation(pronunciationId);
        return pronunciation is not null && _pronunciations.Remove(pronunciation);
    }
}
