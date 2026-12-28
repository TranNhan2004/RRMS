using RRMS.Application.Interfaces.Repositories.RoomCodes;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.RoomCodes;

public class RoomCodeQueryRepository : GenericQueryRepository<RoomCode>, IRoomCodeQueryRepository
{
    public RoomCodeQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }
}
