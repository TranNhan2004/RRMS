using RRMS.Application.Interfaces.Repositories.Users;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Users;

public class UserCommandRepository : GenericCommandRepository<User>, IUserCommandRepository
{
    public UserCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
