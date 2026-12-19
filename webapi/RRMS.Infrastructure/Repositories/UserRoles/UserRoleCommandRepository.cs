using RRMS.Application.Interfaces.Repositories.UserRoles;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.UserRoles;

public class UserRoleCommandRepository : GenericCommandRepository<UserRole>, IUserRoleCommandRepository
{
    public UserRoleCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
