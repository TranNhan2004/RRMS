using RRMS.Application.Interfaces.Repositories.RoomCharges;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.RoomCharges;

public class RoomChargeQueryRepository : GenericQueryRepository<RoomCharge>, IRoomChargeQueryRepository
{
    public RoomChargeQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }
}
