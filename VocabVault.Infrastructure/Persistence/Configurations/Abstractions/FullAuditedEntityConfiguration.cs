using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

public abstract class FullAuditedEntityConfiguration<TEntity, TKey>
    : AuditableEntityConfiguration<TEntity, TKey>
    where TEntity : FullAuditedEntity<TKey>
    where TKey : notnull
{
    public override void Configure(EntityTypeBuilder<TEntity> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.IsDeleted)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.DeletedAt);

        builder.Property(x => x.DeletedBy);
    }
}
