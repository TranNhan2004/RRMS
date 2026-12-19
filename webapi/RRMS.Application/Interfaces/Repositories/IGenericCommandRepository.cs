using System.Linq.Expressions;

namespace RRMS.Application.Interfaces.Repositories;

public interface IGenericCommandRepository<T> where T : class
{
    Task<T?> FindFirstByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        bool trackChanges = true,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> FindAllAsync(
        bool trackChanges = true,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> FindAllByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        bool trackChanges = true,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default);

    T Add(T entity);
    IReadOnlyList<T> AddRange(IReadOnlyList<T> entities);
    void Remove(T entity);
    void RemoveRange(IReadOnlyList<T> entities);
}
