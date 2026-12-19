using RRMS.Application.Interfaces.Repositories.UserProfiles;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.UserProfiles;

public class UserProfileCommandRepository : GenericCommandRepository<UserProfile>, IUserProfileCommandRepository
{
    public UserProfileCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
