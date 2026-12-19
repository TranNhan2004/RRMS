using RRMS.Application.Interfaces.Repositories.Provinces;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Provinces;

public class ProvinceCommandRepository : GenericCommandRepository<Province>, IProvinceCommandRepository
{
    public ProvinceCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
