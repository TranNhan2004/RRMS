using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RRMS.Application.Interfaces.Repositories;

namespace RRMS.Infrastructure.Repositories;

public abstract class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly Serilog.ILogger _logger;
    protected readonly DbContext _dbContext;

    protected GenericRepository(Serilog.ILogger logger, DbContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;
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

    public virtual async Task<T?> FindFirstByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        IReadOnlyList<(Expression<Func<T, object?>> Field, bool IsAscending)>? orderBy = null,
        bool trackChanges = false,
        bool ignoreSoftDeletedQueryFilter = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<T> query = _dbContext.Set<T>();
        if (ignoreSoftDeletedQueryFilter)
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
        if (orderBy is { Count: > 0 })
        {
            IOrderedQueryable<T>? orderedQuery = null;
            foreach (var (field, isAscending) in orderBy)
            {
                orderedQuery = orderedQuery is null
                    ? isAscending ? query.OrderBy(field) : query.OrderByDescending(field)
                    : isAscending ? orderedQuery.ThenBy(field) : orderedQuery.ThenByDescending(field);
            }
            query = orderedQuery!;
        }
        if (!trackChanges)
        {
            return await query.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        }
        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> FindAllAsync(
        bool trackChanges = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<T> query = _dbContext.Set<T>();
        if (!trackChanges)
        {
            return await query.AsNoTracking().ToListAsync(cancellationToken);
        }
        return await query.ToListAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> FindAllByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        IReadOnlyList<(Expression<Func<T, object?>> Field, bool IsAscending)>? orderBy = null,
        int? limit = null,
        bool trackChanges = false,
        bool ignoreSoftDeletedQueryFilter = false,
        CancellationToken cancellationToken = default)
    {
        if (limit is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        IQueryable<T> query = _dbContext.Set<T>();
        if (ignoreSoftDeletedQueryFilter)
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
        if (orderBy is { Count: > 0 })
        {
            IOrderedQueryable<T>? orderedQuery = null;
            foreach (var (field, isAscending) in orderBy)
            {
                orderedQuery = orderedQuery is null
                    ? isAscending ? query.OrderBy(field) : query.OrderByDescending(field)
                    : isAscending ? orderedQuery.ThenBy(field) : orderedQuery.ThenByDescending(field);
            }
            query = orderedQuery!;
        }
        if (limit is not null)
        {
            query = query.Take(limit.Value);
        }

        if (!trackChanges)
        {
            return await query.AsNoTracking().ToListAsync(cancellationToken);
        }
        return await query.ToListAsync(cancellationToken);
    }
}
