using RRMS.Application.Models.Common;
using RRMS.Application.Models.Rooms;

namespace RRMS.Application.Interfaces.Services.Rooms;

public interface IRoomQueryService
{
    Task<FilterResult<GetFilteredRoomsForTenantResponseItemModel>> GetFilteredRoomsForTenantAsync(
        GetFilteredRoomsForTenantRequestModel request,
        CancellationToken cancellationToken = default);
}
