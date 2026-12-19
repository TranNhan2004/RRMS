using RRMS.Application.Interfaces.Repositories.RoomImages;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.RoomImages;

public class RoomImageQueryRepository : GenericQueryRepository<RoomImage>, IRoomImageQueryRepository
{
    public RoomImageQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }
}
