using RRMS.Application.Interfaces.Repositories.UserIdentities;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.UserIdentities;

public class UserIdentityCommandRepository : GenericCommandRepository<UserIdentity>, IUserIdentityCommandRepository
{
    public UserIdentityCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
