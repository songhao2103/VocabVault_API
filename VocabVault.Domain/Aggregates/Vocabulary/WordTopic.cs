namespace VocabVault.Domain.Aggregates.Vocabulary;

public class WordTopic
{
    public Guid WordId { get; private set; }
    public Guid TopicId { get; private set; }
    public Word Word { get; private set; } = null!;
    public Topic Topic { get; private set; } = null!;

    private WordTopic() { }

    private WordTopic(Guid wordId, Guid topicId)
    {
        WordId = wordId;
        TopicId = topicId;
    }

    public static WordTopic Create(Guid wordId, Guid topicId) => new(wordId, topicId);
}
