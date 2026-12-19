using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories;

public abstract class GenericCommandRepository<T> : IGenericCommandRepository<T> where T : class
{
    protected readonly Serilog.ILogger _logger;
    protected readonly RRMSCommandDbContext _dbContext;

    protected GenericCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;
    }

    public virtual async Task<T?> FindFirstByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        bool trackChanges = true,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<T> query = _dbContext.Set<T>();
        if (ignoreQueryFilters)
        {
            query = query.IgnoreQueryFilters();
        }
        if (conditions is not null)
        {
            query = query.Where(conditions);
        }
        if (include is not null)
        {
            foreach (var navigation in include)
            {
                query = query.Include(navigation);
            }
        }
        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }
        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> FindAllAsync(
        bool trackChanges = true,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<T> query = _dbContext.Set<T>();
        if (ignoreQueryFilters)
        {
            query = query.IgnoreQueryFilters();
        }
        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }
        return await query.ToListAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> FindAllByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        bool trackChanges = true,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<T> query = _dbContext.Set<T>();
        if (ignoreQueryFilters)
        {
            query = query.IgnoreQueryFilters();
        }
        if (conditions is not null)
        {
            query = query.Where(conditions);
        }
        if (include is not null)
        {
            foreach (var navigation in include)
            {
                query = query.Include(navigation);
            }
        }
        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }
        return await query.ToListAsync(cancellationToken);
    }

    public virtual T Add(T entity)
    {
        _dbContext.Set<T>().Add(entity);
        return entity;
    }

    public virtual IReadOnlyList<T> AddRange(IReadOnlyList<T> entities)
    {
        _dbContext.Set<T>().AddRange(entities);
        return entities;
    }

    public virtual void Remove(T entity)
    {
        _dbContext.Set<T>().Remove(entity);
    }

    public virtual void RemoveRange(IReadOnlyList<T> entities)
    {
        _dbContext.Set<T>().RemoveRange(entities);
    }
}
