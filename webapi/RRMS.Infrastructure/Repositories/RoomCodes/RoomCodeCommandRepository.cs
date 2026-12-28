using RRMS.Application.Interfaces.Repositories.RoomCodes;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.RoomCodes;

public class RoomCodeCommandRepository : GenericCommandRepository<RoomCode>, IRoomCodeCommandRepository
{
    public RoomCodeCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
