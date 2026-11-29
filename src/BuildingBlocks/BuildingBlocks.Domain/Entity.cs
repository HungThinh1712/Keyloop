namespace BuildingBlocks.Domain;

public abstract class Entity
{
    public Guid Id { get; protected set; }

    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("An entity id is required.");
        }

        Id = id;
    }

    protected Entity()
    {
    }
}
