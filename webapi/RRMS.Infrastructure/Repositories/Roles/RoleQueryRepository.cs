using RRMS.Application.Interfaces.Repositories.Roles;
using Microsoft.EntityFrameworkCore;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Roles;

public class RoleQueryRepository : GenericQueryRepository<Role>, IRoleQueryRepository
{
    public RoleQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext appDbContext)
        : base(logger, appDbContext)
    {
    }

    public Task<Role?> FindByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        _dbContext.Set<Role>().SingleOrDefaultAsync(role => role.Code == code, cancellationToken);
}
