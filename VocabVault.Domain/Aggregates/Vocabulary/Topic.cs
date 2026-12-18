using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

/// <summary>Danh mục chủ đề dùng chung, do hệ thống quản lý.</summary>
public class Topic : BaseEntity<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    private readonly List<WordTopic> _wordTopics = [];
    public IReadOnlyCollection<WordTopic> WordTopics => _wordTopics.AsReadOnly();

    private Topic() { }

    public static Topic Create(string name, string? description = null) => Create(Guid.NewGuid(), name, description);

    public static Topic Create(Guid id, string name, string? description = null)
    {
        var normalized = VocabularyText.Require(name, nameof(name));
        return new Topic
        {
            Id = id,
            Name = normalized,
            Slug = VocabularyText.ToSlug(normalized),
            Description = VocabularyText.NormalizeOptional(description)
        };
    }
}
