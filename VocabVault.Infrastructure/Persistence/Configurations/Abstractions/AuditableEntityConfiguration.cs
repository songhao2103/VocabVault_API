using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VocabVault.Domain.Common.Abstractions;

namespace VocabVault.Infrastructure.Persistence.Configurations.Abstractions;

public abstract class AuditableEntityConfiguration<TEntity, TKey>
    : BaseEntityConfiguration<TEntity, TKey>
    where TEntity : AuditableEntity<TKey>
    where TKey : notnull
{
    public override void Configure(EntityTypeBuilder<TEntity> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.UpdatedBy);
    }
}