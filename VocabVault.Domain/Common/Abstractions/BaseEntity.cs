namespace VocabVault.Domain.Common.Abstractions;

public abstract class BaseEntity<TKey> where TKey : notnull
{
    public TKey Id { get; protected set; } = default!;


    // Equality theo Id, không theo reference
    public override bool Equals(object? obj)
    {
        if (obj is not BaseEntity<TKey> other) return false;
        if (ReferenceEquals(this, other)) return true;
        if (GetType() != other.GetType()) return false;
        if (EqualityComparer<TKey>.Default.Equals(Id, default!) ||
            EqualityComparer<TKey>.Default.Equals(other.Id, default!)) return false;

        return Id.Equals(other.Id);
    }

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(BaseEntity<TKey>? a, BaseEntity<TKey>? b)
        => a is null ? b is null : a.Equals(b);

    public static bool operator !=(BaseEntity<TKey>? a, BaseEntity<TKey>? b) => !(a == b);
}
