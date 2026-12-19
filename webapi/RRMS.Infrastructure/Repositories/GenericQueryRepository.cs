using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories;

public abstract class GenericQueryRepository<T> : IGenericQueryRepository<T> where T : class
{
    protected readonly Serilog.ILogger _logger;
    protected readonly DbContext _dbContext;

    protected GenericQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;
    }

    public virtual async Task<T?> FindFirstByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        IReadOnlyList<(Expression<Func<T, object?>> Field, bool IsAscending)>? orderBy = null,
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
        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> FindAllAsync(
        CancellationToken cancellationToken = default)
    {
        IQueryable<T> query = _dbContext.Set<T>();
        return await query.ToListAsync(cancellationToken);
    }

    public virtual async Task<IReadOnlyList<T>> FindAllByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        IReadOnlyList<(Expression<Func<T, object?>> Field, bool IsAscending)>? orderBy = null,
        int? limit = null,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default)
    {
        if (limit is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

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

        return await query.ToListAsync(cancellationToken);
    }
}
