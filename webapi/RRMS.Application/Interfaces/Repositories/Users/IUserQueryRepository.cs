using RRMS.Application.Models.Users;
using RRMS.Application.Models.Common;
using RRMS.Domain.Entities;

namespace RRMS.Application.Interfaces.Repositories.Users;

public interface IUserQueryRepository : IGenericQueryRepository<User>
{
    Task<FilterResult<GetFilteredUserResponseItemModel>> FindFilteredUsersAsync(
        GetFilteredUsersRequestModel request,
        CancellationToken cancellationToken = default);

    Task<int> FindActiveUserCountAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    Task<bool> FindEmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<GetCurrentUserResponseModel?> FindCurrentUserAsync(
        Guid userId,
        string activeRoleCode,
        CancellationToken cancellationToken = default);

    Task<LocalBypassUserResponseModel?> FindLocalBypassUserAsync(
        string email,
        string activeRoleCode,
        CancellationToken cancellationToken = default);
}
