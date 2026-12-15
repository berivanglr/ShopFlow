namespace ShopFlow.Domain.Common;

public interface IAuditableEntity
{
    DateTime CreatedAt { get; }
    DateTime? UpdatedAt { get; }
    void SetCreated(DateTime utcNow);
    void SetUpdated(DateTime utcNow);
}

public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTime? DeletedAt { get; }
    void SoftDelete(DateTime utcNow);
    void Restore();
}

public abstract class BaseEntity : IAuditableEntity, ISoftDeletable
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public void SetCreated(DateTime utcNow)
    {
        CreatedAt = utcNow;
    }

    public void SetUpdated(DateTime utcNow)
    {
        UpdatedAt = utcNow;
    }

    public void SoftDelete(DateTime utcNow)
    {
        if (IsDeleted) return;

        IsDeleted = true;
        DeletedAt = utcNow;
    }

    public void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
    }
}