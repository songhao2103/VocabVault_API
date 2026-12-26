using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

/// <summary>
/// Aggregate root của sổ từ vựng cá nhân. Quản lý vòng đời WordSense (kèm WordExample)
/// và WordForm (kèm WordPronunciation).
/// </summary>
public class Word : FullAuditedEntity<Guid>
{
    public Guid UserId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? Note { get; private set; }

    /// <summary>Độ phổ biến theo thang <see cref="WordPopularity"/>; null khi chưa được đánh giá.</summary>
    public int? Popularity { get; private set; }

    /// <summary>Người dùng tự đánh dấu đã thuộc từ này.</summary>
    public bool IsLearned { get; private set; }

    private readonly List<WordSense> _senses = [];
    private readonly List<WordForm> _forms = [];
    private readonly List<WordTopic> _wordTopics = [];
    public IReadOnlyCollection<WordSense> Senses => _senses.AsReadOnly();
    public IReadOnlyCollection<WordForm> Forms => _forms.AsReadOnly();
    public IReadOnlyCollection<WordTopic> WordTopics => _wordTopics.AsReadOnly();

    private Word() { }

    public static Word Create(Guid userId, string text, string? note = null)
    {
        if (userId == Guid.Empty) throw new ArgumentException("UserId không hợp lệ.", nameof(userId));
        var normalized = VocabularyText.Require(text, nameof(text));
        return new Word
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Text = normalized,
            Slug = VocabularyText.ToSlug(normalized),
            Note = VocabularyText.NormalizeOptional(note)
        };
    }

    public bool IsOwnedBy(Guid userId) => UserId == userId;

    public void Update(string text, string? note)
    {
        var normalized = VocabularyText.Require(text, nameof(text));

        // Giữ form Base đồng bộ với Text nếu trước đó nó đang trùng với Text cũ.
        var baseForm = GetBaseForm();
        if (baseForm is not null && baseForm.FormText == Text)
            baseForm.Update(WordFormType.Base, normalized, baseForm.Note);

        Text = normalized;
        Slug = VocabularyText.ToSlug(normalized);
        Note = VocabularyText.NormalizeOptional(note);
    }

    public void SetPopularity(int? popularity)
    {
        if (popularity is { } value && !WordPopularity.IsValid(value))
            throw new ArgumentOutOfRangeException(nameof(popularity));
        Popularity = popularity;
    }

    public void SetLearned(bool isLearned) => IsLearned = isLearned;

    // ---------- Senses ----------

    public WordSense AddSense(
        string partOfSpeech,
        string vietnameseMeaning,
        string? englishDefinition,
        int? senseOrder,
        string? note)
    {
        var order = senseOrder ?? (_senses.Count == 0 ? 1 : _senses.Max(x => x.SenseOrder) + 1);
        var sense = WordSense.Create(Id, partOfSpeech, vietnameseMeaning, englishDefinition, order, note);
        _senses.Add(sense);
        return sense;
    }

    public WordSense? FindSense(Guid senseId) => _senses.FirstOrDefault(x => x.Id == senseId);

    public WordSense? FindSenseByExampleId(Guid exampleId)
        => _senses.FirstOrDefault(x => x.Examples.Any(e => e.Id == exampleId));

    public bool RemoveSense(Guid senseId)
    {
        var sense = FindSense(senseId);
        return sense is not null && _senses.Remove(sense);
    }

    // ---------- Forms ----------

    public WordForm? GetBaseForm() => _forms.FirstOrDefault(x => x.FormType == WordFormType.Base);

    /// <summary>Mỗi Word chỉ có tối đa một form Base; các FormType khác cho phép nhiều biến thể.</summary>
    public bool CanUseFormType(string formType, Guid? exceptFormId = null)
    {
        var normalized = WordFormType.Normalize(formType);
        if (normalized is null) return false;
        if (normalized != WordFormType.Base) return true;
        return !_forms.Any(x => x.FormType == WordFormType.Base && x.Id != exceptFormId);
    }

    public WordForm AddForm(string formType, string formText, string? note)
    {
        if (!CanUseFormType(formType))
            throw new InvalidOperationException("Word đã có form Base hoặc FormType không hợp lệ.");

        var form = WordForm.Create(Id, formType, formText, note);
        _forms.Add(form);
        return form;
    }

    /// <summary>Tạo form Base từ Text nếu Word chưa có.</summary>
    public WordForm? EnsureBaseForm()
        => GetBaseForm() is null ? AddForm(WordFormType.Base, Text, null) : null;

    public void UpdateForm(Guid formId, string formType, string formText, string? note)
    {
        var form = FindForm(formId) ?? throw new InvalidOperationException("WordForm không thuộc Word này.");
        if (!CanUseFormType(formType, formId))
            throw new InvalidOperationException("Word đã có form Base hoặc FormType không hợp lệ.");
        form.Update(formType, formText, note);
    }

    public WordForm? FindForm(Guid formId) => _forms.FirstOrDefault(x => x.Id == formId);

    public WordForm? FindFormByPronunciationId(Guid pronunciationId)
        => _forms.FirstOrDefault(x => x.Pronunciations.Any(p => p.Id == pronunciationId));

    public bool RemoveForm(Guid formId)
    {
        var form = FindForm(formId);
        return form is not null && _forms.Remove(form);
    }

    // ---------- Topics ----------

    public bool HasTopic(Guid topicId) => _wordTopics.Any(x => x.TopicId == topicId);

    public WordTopic AssignTopic(Guid topicId)
    {
        var wordTopic = _wordTopics.FirstOrDefault(x => x.TopicId == topicId);
        if (wordTopic is not null) return wordTopic;
        wordTopic = WordTopic.Create(Id, topicId);
        _wordTopics.Add(wordTopic);
        return wordTopic;
    }

    public bool RemoveTopic(Guid topicId)
    {
        var wordTopic = _wordTopics.FirstOrDefault(x => x.TopicId == topicId);
        return wordTopic is not null && _wordTopics.Remove(wordTopic);
    }
}
