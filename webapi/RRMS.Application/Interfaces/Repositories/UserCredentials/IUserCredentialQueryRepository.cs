using RRMS.Domain.Entities;

namespace RRMS.Application.Interfaces.Repositories.UserCredentials;

public interface IUserCredentialQueryRepository : IGenericQueryRepository<UserCredential>
{
    Task<IReadOnlyList<UserCredential>> FindByIdentityAsync(
        string identity,
        CancellationToken cancellationToken = default);
}
