using RRMS.Application.Interfaces.Repositories.Rooms;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Rooms;

public class RoomCommandRepository : GenericCommandRepository<Room>, IRoomCommandRepository
{
    public RoomCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
