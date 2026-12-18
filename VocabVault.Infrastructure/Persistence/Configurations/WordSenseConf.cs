using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class WordSenseConf : AuditableEntityConfiguration<WordSense, Guid>
{
    public override void Configure(EntityTypeBuilder<WordSense> builder)
    {
        base.Configure(builder);
        builder.ToTable("word_senses");

        builder.Property(x => x.PartOfSpeech).HasMaxLength(30).IsRequired();
        builder.Property(x => x.VietnameseMeaning).HasMaxLength(500).IsRequired();
        builder.Property(x => x.EnglishDefinition).HasMaxLength(1000);
        builder.Property(x => x.SenseOrder).HasDefaultValue(1).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(1000);

        builder.HasIndex(x => x.WordId);

        builder.HasMany(x => x.Examples)
            .WithOne(x => x.WordSense)
            .HasForeignKey(x => x.WordSenseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
