using RRMS.Application.Interfaces.Repositories.Roles;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Roles;

public class RoleCommandRepository : GenericCommandRepository<Role>, IRoleCommandRepository
{
    public RoleCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
