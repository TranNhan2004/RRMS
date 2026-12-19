using RRMS.Domain.Entities;
using RRMS.Application.Models.Authentication;

namespace RRMS.Application.Interfaces.Repositories.UserRoles;

public interface IUserRoleQueryRepository : IGenericQueryRepository<UserRole>
{
    Task<IReadOnlyList<GetEligibleRoleResponseModel>> FindEligibleRoleDetailsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> FindEligibleRoleCodesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
