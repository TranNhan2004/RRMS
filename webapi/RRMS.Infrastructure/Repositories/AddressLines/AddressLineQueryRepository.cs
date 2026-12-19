using RRMS.Application.Interfaces.Repositories.AddressLines;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.AddressLines;

public class AddressLineQueryRepository : GenericQueryRepository<AddressLine>, IAddressLineQueryRepository
{
    public AddressLineQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }
}
