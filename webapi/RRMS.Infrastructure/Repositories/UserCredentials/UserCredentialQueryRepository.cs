using RRMS.Application.Interfaces.Repositories.UserCredentials;
using Microsoft.EntityFrameworkCore;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.UserCredentials;

public class UserCredentialQueryRepository : GenericQueryRepository<UserCredential>, IUserCredentialQueryRepository
{
    public UserCredentialQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }

    public async Task<IReadOnlyList<UserCredential>> FindByIdentityAsync(string identity, CancellationToken cancellationToken = default)
    {
        var query = from credential in _dbContext.Set<UserCredential>().Include(value => value.User)
                    where credential.User.Email.ToLower() == identity ||
                        (credential.User.UserName != null && credential.User.UserName.ToLower() == identity)
                    select credential;
        return await query.Take(2).ToListAsync(cancellationToken);
    }
}
