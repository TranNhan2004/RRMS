using RRMS.Domain.Entities;

namespace RRMS.Application.Interfaces.Repositories.Roles;

public interface IRoleQueryRepository : IGenericQueryRepository<Role>
{
    Task<Role?> FindByCodeAsync(string code, CancellationToken cancellationToken = default);
}
