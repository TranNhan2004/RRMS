using RRMS.Application.Models.Common;
using RRMS.Application.Models.Rooms;
using RRMS.Domain.Entities;

namespace RRMS.Application.Interfaces.Repositories.Rooms;

public interface IRoomQueryRepository : IGenericQueryRepository<Room>
{
    Task<FilterResult<GetFilteredRoomsForTenantResponseItemModel>> FindFilteredRoomsForTenantAsync(
        GetFilteredRoomsForTenantRequestModel request,
        CancellationToken cancellationToken = default);
}
