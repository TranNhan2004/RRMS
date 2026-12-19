using RRMS.Application.Interfaces.Repositories.UserCredentials;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.UserCredentials;

public class UserCredentialCommandRepository : GenericCommandRepository<UserCredential>, IUserCredentialCommandRepository
{
    public UserCredentialCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
