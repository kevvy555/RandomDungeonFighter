namespace RandomDungeonFighter.DAL.Entities;

public abstract class BaseEntity<TKey>
{
    public TKey Id { get; set; } = default!;
}
