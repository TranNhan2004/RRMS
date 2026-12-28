using RRMS.Application.Interfaces.Repositories.RoomCharges;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.RoomCharges;

public class RoomChargeCommandRepository : GenericCommandRepository<RoomCharge>, IRoomChargeCommandRepository
{
    public RoomChargeCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
