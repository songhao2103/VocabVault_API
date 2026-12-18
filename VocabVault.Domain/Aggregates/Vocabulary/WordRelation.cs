using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

/// <summary>
/// Quan hệ giữa hai Word của cùng một User. Mỗi cặp chỉ lưu một bản ghi;
/// với quan hệ hai chiều (Synonym, Antonym, Related, Variant) bản ghi được hiển thị ở cả hai phía.
/// </summary>
public class WordRelation : AuditableEntity<Guid>
{
    public Guid SourceWordId { get; private set; }
    public Guid TargetWordId { get; private set; }
    public string RelationType { get; private set; } = string.Empty;
    public string? Note { get; private set; }

    public Word SourceWord { get; private set; } = null!;
    public Word TargetWord { get; private set; } = null!;

    private WordRelation() { }

    public static WordRelation Create(Word source, Word target, string relationType, string? note)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        if (source.Id == target.Id)
            throw new InvalidOperationException("Không thể tạo quan hệ của một từ với chính nó.");
        if (source.UserId != target.UserId)
            throw new InvalidOperationException("Hai từ phải thuộc cùng một người dùng.");

        var relation = new WordRelation
        {
            Id = Guid.NewGuid(),
            SourceWordId = source.Id,
            TargetWordId = target.Id
        };
        relation.Update(relationType, note);
        return relation;
    }

    public bool Involves(Guid wordId) => SourceWordId == wordId || TargetWordId == wordId;

    public Guid GetOtherWordId(Guid wordId) => SourceWordId == wordId ? TargetWordId : SourceWordId;

    /// <summary>Hai quan hệ được coi là trùng nếu cùng loại và cùng cặp từ (bỏ qua chiều với loại hai chiều).</summary>
    public bool IsSameAs(Guid sourceWordId, Guid targetWordId, string relationType)
    {
        if (RelationType != relationType) return false;
        if (SourceWordId == sourceWordId && TargetWordId == targetWordId) return true;
        return WordRelationType.IsSymmetric(relationType)
               && SourceWordId == targetWordId && TargetWordId == sourceWordId;
    }

    private void Update(string relationType, string? note)
    {
        RelationType = VocabularyTypeSet.Require(WordRelationType.All, relationType, nameof(relationType));
        Note = VocabularyText.NormalizeOptional(note);
    }
}
