using RRMS.Application.Interfaces.Repositories.UserProfiles;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.UserProfiles;

public class UserProfileQueryRepository : GenericQueryRepository<UserProfile>, IUserProfileQueryRepository
{
    public UserProfileQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }
}
