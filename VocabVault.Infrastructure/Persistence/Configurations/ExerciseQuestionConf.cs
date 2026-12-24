using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class ExerciseQuestionConf : BaseEntityConfiguration<ExerciseQuestion, Guid>
{
    public override void Configure(EntityTypeBuilder<ExerciseQuestion> builder)
    {
        base.Configure(builder);
        builder.ToTable("exercise_questions");

        builder.Property(x => x.Type).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Content).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.AnswerKey).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.SubmittedAnswer).HasColumnType("jsonb");
        builder.Property(x => x.Feedback).HasColumnType("jsonb");
        builder.Property(x => x.Score).HasPrecision(3, 2);
        builder.Ignore(x => x.IsOpen);

        builder.HasIndex(x => new { x.SessionId, x.QuestionOrder }).IsUnique();

        builder.HasMany(x => x.Words)
            .WithOne()
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal class ExerciseQuestionWordConf : IEntityTypeConfiguration<ExerciseQuestionWord>
{
    public void Configure(EntityTypeBuilder<ExerciseQuestionWord> builder)
    {
        builder.ToTable("exercise_question_words");
        builder.HasKey(x => new { x.QuestionId, x.WordId });
        builder.HasIndex(x => x.WordId);
        builder.HasIndex(x => x.WordSenseId);

        // Word chỉ bị xóa mềm nên lịch sử không bao giờ mất liên kết.
        builder.HasOne<Word>()
            .WithMany()
            .HasForeignKey(x => x.WordId)
            .OnDelete(DeleteBehavior.Restrict);

        // Sense bị xóa cứng: giữ lại câu hỏi, chỉ bỏ liên kết tới nghĩa.
        builder.HasOne<WordSense>()
            .WithMany()
            .HasForeignKey(x => x.WordSenseId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
