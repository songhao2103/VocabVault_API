using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class WordFormConf : AuditableEntityConfiguration<WordForm, Guid>
{
    public override void Configure(EntityTypeBuilder<WordForm> builder)
    {
        base.Configure(builder);
        builder.ToTable("word_forms");

        builder.Property(x => x.FormType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.FormText).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(1000);

        // Không unique (WordId, FormText): "read" là Base, PastSimple và PastParticiple.
        builder.HasIndex(x => x.WordId);

        builder.HasMany(x => x.Pronunciations)
            .WithOne(x => x.WordForm)
            .HasForeignKey(x => x.WordFormId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
