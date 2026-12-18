using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class WordRelationConf : AuditableEntityConfiguration<WordRelation, Guid>
{
    public override void Configure(EntityTypeBuilder<WordRelation> builder)
    {
        base.Configure(builder);
        builder.ToTable("word_relations", table =>
            table.HasCheckConstraint("CK_word_relations_not_self", "\"SourceWordId\" <> \"TargetWordId\""));

        builder.Property(x => x.RelationType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(1000);

        builder.HasIndex(x => new { x.SourceWordId, x.RelationType });
        builder.HasIndex(x => new { x.SourceWordId, x.TargetWordId, x.RelationType }).IsUnique();
        builder.HasIndex(x => x.TargetWordId);

        builder.HasOne(x => x.SourceWord)
            .WithMany()
            .HasForeignKey(x => x.SourceWordId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TargetWord)
            .WithMany()
            .HasForeignKey(x => x.TargetWordId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
