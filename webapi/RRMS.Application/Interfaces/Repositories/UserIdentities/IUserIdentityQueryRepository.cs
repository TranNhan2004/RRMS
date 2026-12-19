using RRMS.Domain.Entities;

namespace RRMS.Application.Interfaces.Repositories.UserIdentities;

public interface IUserIdentityQueryRepository : IGenericQueryRepository<UserIdentity>
{
    Task<Guid?> FindGoogleUserIdAsync(string subject, CancellationToken cancellationToken = default);
    Task<bool> FindGoogleLinkExistsAsync(Guid userId, string subject, CancellationToken cancellationToken = default);
}
