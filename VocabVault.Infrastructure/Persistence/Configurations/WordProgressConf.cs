using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class WordProgressConf : BaseEntityConfiguration<WordProgress, Guid>
{
    public override void Configure(EntityTypeBuilder<WordProgress> builder)
    {
        base.Configure(builder);
        // Tên bảng và cột được dùng trong SQL của ExerciseRepository.AddProgressAsync.
        builder.ToTable("word_progress");

        builder.Property(x => x.ExerciseType).HasMaxLength(30).IsRequired();

        builder.HasIndex(x => new { x.WordId, x.ExerciseType }).IsUnique();
        builder.HasIndex(x => x.UserId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Word>()
            .WithMany()
            .HasForeignKey(x => x.WordId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
