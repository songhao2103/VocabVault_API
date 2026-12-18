using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class WordPronunciationConf : AuditableEntityConfiguration<WordPronunciation, Guid>
{
    public override void Configure(EntityTypeBuilder<WordPronunciation> builder)
    {
        base.Configure(builder);
        builder.ToTable("word_pronunciations");

        builder.Property(x => x.Accent).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Ipa).HasMaxLength(200).IsRequired();
        builder.Property(x => x.AudioUrl).HasMaxLength(1000);
        builder.Property(x => x.AudioSource).HasMaxLength(30);

        builder.HasIndex(x => x.WordFormId);
    }
}
