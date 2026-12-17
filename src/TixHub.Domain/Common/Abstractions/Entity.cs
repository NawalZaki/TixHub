namespace TixHub.Domain.Common.Abstractions;

public abstract class Entity<TId>
{
    protected Entity(TId id) => Id = id;
    protected Entity() { } // EF Core

    public TId Id { get; private set; } = default!;

    public override bool Equals(object? obj)
    {
        if (obj is not Entity<TId> other) return false;
        if (ReferenceEquals(this, other)) return true;
        return Id!.Equals(other.Id);
    }

    public override int GetHashCode() => Id!.GetHashCode();
}
