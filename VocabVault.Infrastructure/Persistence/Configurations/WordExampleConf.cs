using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class WordExampleConf : AuditableEntityConfiguration<WordExample, Guid>
{
    public override void Configure(EntityTypeBuilder<WordExample> builder)
    {
        base.Configure(builder);
        builder.ToTable("word_examples");

        builder.Property(x => x.EnglishText).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.VietnameseText).HasMaxLength(1000);
        builder.Property(x => x.Note).HasMaxLength(1000);

        builder.HasIndex(x => x.WordSenseId);
    }
}
