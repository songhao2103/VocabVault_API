using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class WordConf : FullAuditedEntityConfiguration<Word, Guid>
{
    public override void Configure(EntityTypeBuilder<Word> builder)
    {
        base.Configure(builder);
        builder.ToTable("words");

        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.Text).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(1000);
        builder.Property(x => x.IsLearned).HasDefaultValue(false);

        // Chỉ áp unique cho bản ghi chưa xóa mềm để người dùng có thể tạo lại từ đã xóa.
        builder.HasIndex(x => new { x.UserId, x.Slug })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = 0");
        builder.HasIndex(x => new { x.UserId, x.CreatedAt });

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Senses)
            .WithOne(x => x.Word)
            .HasForeignKey(x => x.WordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Forms)
            .WithOne(x => x.Word)
            .HasForeignKey(x => x.WordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.WordTopics)
            .WithOne(x => x.Word)
            .HasForeignKey(x => x.WordId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
