using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class ExerciseSessionConf : AuditableEntityConfiguration<ExerciseSession, Guid>
{
    public override void Configure(EntityTypeBuilder<ExerciseSession> builder)
    {
        base.Configure(builder);
        builder.ToTable("exercise_sessions");

        builder.Property(x => x.Mode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Type).HasMaxLength(30);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();

        builder.HasIndex(x => new { x.UserId, x.CreatedAt });

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Topic>()
            .WithMany()
            .HasForeignKey(x => x.TopicId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.Questions)
            .WithOne(x => x.Session)
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
