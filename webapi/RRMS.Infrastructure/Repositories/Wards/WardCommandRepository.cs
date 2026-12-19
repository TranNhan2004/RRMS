using RRMS.Application.Interfaces.Repositories.Wards;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Wards;

public class WardCommandRepository : GenericCommandRepository<Ward>, IWardCommandRepository
{
    public WardCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
