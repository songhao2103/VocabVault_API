using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class PronunciationAudioConf : AuditableEntityConfiguration<PronunciationAudio, Guid>
{
    public override void Configure(EntityTypeBuilder<PronunciationAudio> builder)
    {
        base.Configure(builder);
        builder.ToTable("pronunciation_audios");

        builder.Property(x => x.NormalizedText).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Accent).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(200);
        builder.Property(x => x.SourceUrl).HasMaxLength(2000);
        builder.Property(x => x.Author).HasMaxLength(PronunciationAudio.AuthorMaxLength);
        builder.Property(x => x.License).HasMaxLength(200);
        builder.Property(x => x.LicenseUrl).HasMaxLength(1000);
        builder.Property(x => x.LastError).HasMaxLength(PronunciationAudio.LastErrorMaxLength);

        builder.HasIndex(x => new { x.NormalizedText, x.Accent }).IsUnique();
        builder.HasIndex(x => x.NextAttemptAt);
    }
}
