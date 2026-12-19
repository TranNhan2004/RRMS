using RRMS.Application.Models.Users;
using RRMS.Application.Models.Common;

namespace RRMS.Application.Interfaces.Services.Users;

public interface IUserQueryService
{
    Task<FilterResult<GetFilteredUserResponseItemModel>> GetFilteredUsersAsync(
        GetFilteredUsersRequestModel request,
        CancellationToken cancellationToken = default);

    Task<GetCurrentUserResponseModel> GetCurrentUserAsync(CancellationToken cancellationToken = default);
}
