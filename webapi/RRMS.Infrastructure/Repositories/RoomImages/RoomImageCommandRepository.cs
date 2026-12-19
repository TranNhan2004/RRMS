using RRMS.Application.Interfaces.Repositories.RoomImages;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.RoomImages;

public class RoomImageCommandRepository : GenericCommandRepository<RoomImage>, IRoomImageCommandRepository
{
    public RoomImageCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
