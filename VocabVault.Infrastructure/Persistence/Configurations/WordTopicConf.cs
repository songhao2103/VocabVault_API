using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Vocabulary;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class WordTopicConf : IEntityTypeConfiguration<WordTopic>
{
    public void Configure(EntityTypeBuilder<WordTopic> builder)
    {
        builder.ToTable("word_topics");
        builder.HasKey(x => new { x.WordId, x.TopicId });
        builder.HasIndex(x => x.TopicId);
        builder.HasOne(x => x.Word).WithMany(x => x.WordTopics).HasForeignKey(x => x.WordId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Topic).WithMany(x => x.WordTopics).HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.Restrict);
    }
}
