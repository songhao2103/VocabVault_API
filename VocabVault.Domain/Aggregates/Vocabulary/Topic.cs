using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Domain.Aggregates.Vocabulary;

/// <summary>Chủ đề từ vựng: của hệ thống (UserId null, dùng chung, chỉ đọc) hoặc của riêng một người dùng.</summary>
public class Topic : BaseEntity<Guid>
{
    public Guid? UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    public bool IsSystem => UserId is null;

    private readonly List<WordTopic> _wordTopics = [];
    public IReadOnlyCollection<WordTopic> WordTopics => _wordTopics.AsReadOnly();

    private Topic() { }

    public static Topic Create(Guid userId, string name, string? description = null)
    {
        var topic = new Topic { Id = Guid.NewGuid(), UserId = userId };
        topic.Update(name, description);
        return topic;
    }

    public void Update(string name, string? description)
    {
        Name = VocabularyText.Require(name, nameof(name));
        Slug = VocabularyText.ToSlug(Name);
        Description = VocabularyText.NormalizeOptional(description);
    }
}
