using System.Linq.Expressions;

namespace RRMS.Application.Interfaces.Repositories;

public interface IGenericRepository<T> where T : class
{
    Task<T?> FindFirstByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        IReadOnlyList<(Expression<Func<T, object?>> Field, bool IsAscending)>? orderBy = null,
        bool trackChanges = false,
        bool ignoreSoftDeletedQueryFilter = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> FindAllAsync(
        bool trackChanges = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> FindAllByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        IReadOnlyList<(Expression<Func<T, object?>> Field, bool IsAscending)>? orderBy = null,
        int? limit = null,
        bool trackChanges = false,
        bool ignoreSoftDeletedQueryFilter = false,
        CancellationToken cancellationToken = default);

    T Add(T entity);
    IReadOnlyList<T> AddRange(IReadOnlyList<T> entities);
}
