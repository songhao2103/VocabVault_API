using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations;

internal class TopicConf : BaseEntityConfiguration<Topic, Guid>
{
    public override void Configure(EntityTypeBuilder<Topic> builder)
    {
        base.Configure(builder);
        builder.ToTable("topics");

        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);

        builder.Ignore(x => x.IsSystem);

        // Slug là duy nhất trong nhóm chủ đề hệ thống, và duy nhất trong phạm vi từng người dùng
        // (PostgreSQL coi các UserId null là khác nhau nên cần index riêng cho chủ đề hệ thống).
        builder.HasIndex(x => x.Slug).IsUnique().HasFilter("\"UserId\" IS NULL");
        builder.HasIndex(x => new { x.UserId, x.Slug }).IsUnique();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Xóa chủ đề chỉ xóa liên kết với từ, không xóa từ.
        builder.HasMany(x => x.WordTopics)
            .WithOne(x => x.Topic)
            .HasForeignKey(x => x.TopicId)
            .OnDelete(DeleteBehavior.Cascade);

        // Danh mục chủ đề khởi tạo (catalog hệ thống, không phải dữ liệu từ vựng mẫu).
        builder.HasData(
            Seed("87b8007b-bfe3-4e94-825f-027bde6b6dda", "Business", "business"),
            Seed("ddb06687-5616-41be-bf88-0f139e054f64", "Technology", "technology"),
            Seed("d11af51e-1089-4066-baf3-d73645dfbda8", "Travel", "travel"),
            Seed("8fe1ee6e-7ae8-4a39-aca8-466decd257a1", "Education", "education"),
            Seed("98f54114-80eb-4630-bd28-6cb2ab5c4fd4", "Food", "food"),
            Seed("ce14f1c4-42a7-477e-bcfe-cec9671947d2", "Daily Life", "daily-life"));
    }

    private static object Seed(string id, string name, string slug)
        => new { Id = Guid.Parse(id), Name = name, Slug = slug, Description = (string?)null };
}
