using RRMS.Application.Interfaces.Repositories.UserIdentities;
using Microsoft.EntityFrameworkCore;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Uam;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.UserIdentities;

public class UserIdentityQueryRepository : GenericQueryRepository<UserIdentity>, IUserIdentityQueryRepository
{
    public UserIdentityQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }

    public Task<Guid?> FindGoogleUserIdAsync(string subject, CancellationToken cancellationToken = default) =>
        _dbContext.Set<UserIdentity>()
            .Where(identity => identity.Provider == UserIdentityProvider.Google && identity.ProviderSubject == subject)
            .Select(identity => (Guid?)identity.UserId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> FindGoogleLinkExistsAsync(Guid userId, string subject, CancellationToken cancellationToken = default) =>
        _dbContext.Set<UserIdentity>().AnyAsync(identity => identity.UserId == userId ||
            (identity.Provider == UserIdentityProvider.Google && identity.ProviderSubject == subject), cancellationToken);
}
