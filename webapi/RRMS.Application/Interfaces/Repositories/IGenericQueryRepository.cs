using System.Linq.Expressions;

namespace RRMS.Application.Interfaces.Repositories;

public interface IGenericQueryRepository<T> where T : class
{
    Task<T?> FindFirstByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        IReadOnlyList<(Expression<Func<T, object?>> Field, bool IsAscending)>? orderBy = null,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> FindAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<T>> FindAllByConditionAsync(
        Expression<Func<T, bool>>? conditions = null,
        IReadOnlyList<Expression<Func<T, object?>>>? include = null,
        IReadOnlyList<(Expression<Func<T, object?>> Field, bool IsAscending)>? orderBy = null,
        int? limit = null,
        bool ignoreQueryFilters = false,
        CancellationToken cancellationToken = default);
}
