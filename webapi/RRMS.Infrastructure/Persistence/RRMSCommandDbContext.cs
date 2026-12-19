using Microsoft.EntityFrameworkCore;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Domain.Entities;
using RRMS.Domain.Exceptions;
using RRMS.Infrastructure.Persistence.Extensions;

namespace RRMS.Infrastructure.Persistence;

public class RRMSCommandDbContext : RRMSDbContext, IUnitOfWork
{
    internal string? CurrentActorId { get; private set; }

    public RRMSCommandDbContext(DbContextOptions<RRMSCommandDbContext> options) : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.TrackAll;
    }

    public async Task<int> SaveChangesAsync(
        string actorId,
        CancellationToken cancellationToken = default)
    {
        CurrentActorId = actorId;

        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            foreach (var entry in ex.Entries.Where(entry => entry.Entity is User))
            {
                var userName = entry.Property(nameof(User.UserName));
                if (userName.IsModified && userName.OriginalValue == null)
                {
                    var databaseValues = await entry.GetDatabaseValuesAsync(cancellationToken);
                    if (databaseValues?.GetValue<string?>(nameof(User.UserName)) != null)
                    {
                        throw new UnprocessableEntityException("Username can only be set once.");
                    }
                }
            }

            throw new ConflictException("The data was changed by another request. Please retry.");
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
        {
            throw ex.ToConflictException(this);
        }
        finally
        {
            CurrentActorId = null;
        }
    }

    public async Task<int> SaveChangesWithoutAuditAsync(CancellationToken cancellationToken = default)
    {
        CurrentActorId = null;

        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
        {
            throw ex.ToConflictException(this);
        }
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
        {
            throw ex.ToConflictException(this);
        }
    }

}
