namespace Cinema.ServiceDefaults;

public abstract class AuditableEntity
{
    public Guid CreatedBy { get; set; }

    public DateTime CreatedDateTime { get; set; }

    public Guid? ModifiedBy { get; set; }

    public DateTime? ModifiedDateTime { get; set; }
}

public sealed class AuditStamper(ICurrentUserService currentUser, TimeProvider timeProvider)
{
    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public TEntity StampCreated<TEntity>(TEntity entity)
        where TEntity : AuditableEntity =>
        StampCreated(entity, currentUser.UserId);

    public TEntity StampCreated<TEntity>(TEntity entity, Guid createdBy)
        where TEntity : AuditableEntity
    {
        entity.CreatedBy = createdBy;
        entity.CreatedDateTime = UtcNow;
        return entity;
    }

    public TEntity StampModified<TEntity>(TEntity entity)
        where TEntity : AuditableEntity
    {
        entity.ModifiedBy = currentUser.UserId;
        entity.ModifiedDateTime = UtcNow;
        return entity;
    }
}
